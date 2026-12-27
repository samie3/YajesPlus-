#!/usr/bin/env python3
"""Writes YajesPlus/Store/WaWebUnavailable.g.cs: compile-time stand-ins for the public API of lib/WPPHelper.dll
(classes WASender.WPPHelper, WASender.WAPIHelper, WASender.Utils, WaSender.InjectJavaScript).

Why: the Microsoft Store edition (-p:StoreEdition=true) must not ship the vendor DLL that drives WhatsApp Web, but the
shared source still names its members on code paths the Store edition never reaches (every WhatsApp Web tool is shut
by Edition.Store). The Store build compiles this file instead of referencing the DLL: same names and signatures, every
method throws NotSupportedException, so nothing of WhatsApp Web is shipped or can run. The MSI build never sees it.

Run (pip install dnfile):  python tools/store/gen-wa-web-stub.py   (re-run whenever lib/WPPHelper.dll changes)
"""
import os, struct, sys
import dnfile

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DLL = os.path.join(ROOT, "lib", "WPPHelper.dll")
OUT = os.path.join(ROOT, "YajesPlus", "Store", "WaWebUnavailable.g.cs")

pe = dnfile.dnPE(DLL)
T = pe.net.mdtables

PRIM = {0x01: "void", 0x02: "bool", 0x03: "char", 0x04: "sbyte", 0x05: "byte", 0x06: "short", 0x07: "ushort",
        0x08: "int", 0x09: "uint", 0x0A: "long", 0x0B: "ulong", 0x0C: "float", 0x0D: "double", 0x0E: "string",
        0x18: "global::System.IntPtr", 0x19: "global::System.UIntPtr", 0x1C: "object"}
SYSPRIM = {"System.Void": "void", "System.Boolean": "bool", "System.String": "string", "System.Int32": "int",
           "System.Int64": "long", "System.Object": "object", "System.Double": "double", "System.Byte": "byte",
           "System.Char": "char", "System.Single": "float", "System.Int16": "short", "System.UInt32": "uint",
           "System.UInt64": "ulong", "System.UInt16": "ushort", "System.SByte": "sbyte", "System.Decimal": "decimal"}


class Reader:
    def __init__(self, data):
        self.d = data; self.i = 0

    def byte(self):
        b = self.d[self.i]; self.i += 1; return b

    def peek(self):
        return self.d[self.i]

    def uint(self):
        b = self.byte()
        if b & 0x80 == 0:
            return b
        if b & 0xC0 == 0x80:
            return ((b & 0x3F) << 8) | self.byte()
        return ((b & 0x1F) << 24) | (self.byte() << 16) | (self.byte() << 8) | self.byte()


def clean(name):
    name = str(name)
    return name.split("`")[0]


def typeref_name(idx):
    r = T.TypeRef[idx - 1]
    scope = r.ResolutionScope
    if scope is not None and scope.table is not None and scope.table.name == "TypeRef":
        return typeref_name(scope.row_index) + "." + clean(r.TypeName)
    full = (str(r.TypeNamespace) + "." if str(r.TypeNamespace) else "") + clean(r.TypeName)
    raw = (str(r.TypeNamespace) + "." if str(r.TypeNamespace) else "") + str(r.TypeName)
    return SYSPRIM.get(raw, "global::" + full)


def typedef_name(idx):
    r = T.TypeDef[idx - 1]
    full = (str(r.TypeNamespace) + "." if str(r.TypeNamespace) else "") + clean(r.TypeName)
    return "global::" + full


def tdor(rd):
    v = rd.uint(); tag = v & 3; idx = v >> 2
    if tag == 0:
        return typedef_name(idx)
    if tag == 1:
        return typeref_name(idx)
    return sig_type(Reader(T.TypeSpec[idx - 1].Signature.value))


def sig_type(rd):
    e = rd.byte()
    while e in (0x1F, 0x20):  # custom modifiers
        tdor(rd); e = rd.byte()
    if e in PRIM:
        return PRIM[e]
    if e == 0x10:
        return "ref " + sig_type(rd)
    if e in (0x11, 0x12):
        return tdor(rd)
    if e == 0x1D:
        return sig_type(rd) + "[]"
    if e == 0x13:
        return "TC%d" % rd.uint()
    if e == 0x1E:
        return "T%d" % rd.uint()
    if e == 0x15:
        rd.byte()
        base = tdor(rd)
        n = rd.uint()
        args = [sig_type(rd) for _ in range(n)]
        if base == "global::System.Nullable":
            return args[0] + "?"
        return base + "<" + ", ".join(args) + ">"
    if e == 0x14:
        el = sig_type(rd); rank = rd.uint()
        nsz = rd.uint(); [rd.uint() for _ in range(nsz)]
        nlo = rd.uint(); [rd.uint() for _ in range(nlo)]
        return el + "[" + "," * (rank - 1) + "]"
    raise SystemExit("unsupported element type 0x%x" % e)


def method_sig(blob):
    rd = Reader(blob)
    cc = rd.byte()
    gen = rd.uint() if cc & 0x10 else 0
    n = rd.uint()
    ret = sig_type(rd)
    params = [sig_type(rd) for _ in range(n)]
    return gen, ret, params


# Constants (default parameter values) by Param row.
consts = {}
for c in (T.Constant or []):
    if c.Parent.table.name == "Param":
        consts[c.Parent.row_index] = (c.Type, c.Value.value if c.Value else b"")


def literal(ctype, val, ptype):
    if ctype == 0x12:  # class null
        return "null"
    if ctype == 0x0E:
        return '"' + val.decode("utf-16le").replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n").replace("\r", "\\r") + '"'
    if ctype == 0x02:
        return "true" if val[0] else "false"
    fmt = {0x03: "<H", 0x04: "<b", 0x05: "<B", 0x06: "<h", 0x07: "<H", 0x08: "<i", 0x09: "<I", 0x0A: "<q", 0x0B: "<Q", 0x0C: "<f", 0x0D: "<d"}[ctype]
    v = struct.unpack(fmt, val)[0]
    if ctype == 0x03:
        return "'\\u%04x'" % v
    if ctype == 0x0C:
        return repr(v) + "f"
    if ctype == 0x0D:
        return repr(v) + "d"
    if ptype not in ("int", "long", "short", "byte", "sbyte", "uint", "ulong", "ushort", "double", "float"):
        return "(%s)%d" % (ptype, v)  # enum
    return str(v) + ("L" if ctype == 0x0A else "")


def flag(f, name):
    return bool(getattr(f, name, False))


KEYWORDS = {"object", "string", "event", "params", "ref", "out", "in", "base", "class", "default", "operator", "lock", "checked", "fixed", "is", "as", "new", "this", "delegate", "char", "int", "bool", "namespace", "internal", "public", "static", "void", "long", "double", "float", "decimal", "byte", "short", "case", "switch", "do", "for", "foreach", "while", "if", "else", "return", "null", "true", "false", "try", "catch", "finally", "throw", "goto", "using", "virtual", "override", "abstract", "sealed", "const", "readonly", "enum", "struct", "interface", "typeof", "sizeof", "implicit", "explicit", "extern", "unsafe", "volatile", "stackalloc", "continue", "break"}


def ident(n):
    n = str(n)
    return "@" + n if n in KEYWORDS else n


# vendor class name -> neutral stand-in name (see the global using aliases written below)
RENAMED = {"WPPHelper": "WaPageHelper"}

THROW = "throw new global::System.NotSupportedException(global::YajesPlus.Store.WaWebUnavailable.Message)"

out = []
out.append("// <auto-generated> by tools/store/gen-wa-web-stub.py from lib/WPPHelper.dll. Do not edit; re-run the script. </auto-generated>")
out.append("// Microsoft Store edition only (STORE_EDITION): stand-ins for the vendor WhatsApp Web helper, which the Store package")
out.append("// does not ship. Same names and signatures so the shared source compiles; every method throws, nothing runs.")
out.append("#if STORE_EDITION")
out.append("#pragma warning disable CS1998, CS0067, CS0649, CS0169, CS0414, CS1591, CS0108, CS0114")
# 1.0.33: the vendor class name is not written into the Store YajesPlus.exe either. The stand-in class gets a neutral
# name and the shared source keeps calling it by the vendor name through this alias (an alias leaves no name in the
# compiled metadata).
for vendor, neutral in sorted(RENAMED.items()):
    out.append("global using %s = global::WASender.%s;" % (vendor, neutral))
out.append("namespace YajesPlus.Store")
out.append("{")
out.append("\tinternal static class WaWebUnavailable")
out.append("\t{")
out.append('\t\tpublic const string Message = "Not part of the Microsoft Store edition.";')
out.append("\t}")
out.append("}")

rows = list(T.TypeDef)
props_by_type = {}
if T.PropertyMap:
    pm = list(T.PropertyMap)
    for i, m in enumerate(pm):
        start = m.PropertyList[0].row_index if m.PropertyList else None
        props_by_type[m.Parent.row_index] = [p.row for p in m.PropertyList]

semantics = {}
for s in (T.MethodSemantics or []):
    semantics[s.Method.row_index] = (s.Association.row_index, s.Semantics)

count = 0
for ti, td in enumerate(rows, start=1):
    f = td.Flags
    if not flag(f, "tdPublic") or flag(f, "tdInterface"):
        continue
    ns = str(td.TypeNamespace); name = clean(td.TypeName)
    if ns == "WASender" and name in RENAMED:
        name = RENAMED[name]
    is_static = flag(f, "tdAbstract") and flag(f, "tdSealed")
    out.append("namespace " + ns)
    out.append("{")
    out.append("\tpublic %sclass %s" % ("static " if is_static else "", name))
    out.append("\t{")
    # fields
    for fi in td.FieldList:
        fr = fi.row
        ff = fr.Flags
        if not flag(ff, "fdPublic"):
            continue
        rd = Reader(fr.Signature.value); rd.byte()
        ftype = sig_type(rd)
        if flag(ff, "fdLiteral"):
            mods = "public const "
            ci = None
            # constant for a field: parent table Field
            val = None
            for c in (T.Constant or []):
                if c.Parent.table.name == "Field" and c.Parent.row_index == fi.row_index:
                    val = literal(c.Type, c.Value.value, ftype)
            out.append("\t\t%s%s %s = %s;" % (mods, ftype, ident(fr.Name), val))
        else:
            out.append("\t\tpublic %s%s %s;" % ("static " if flag(ff, "fdStatic") else "", ftype, ident(fr.Name)))
    # properties
    accessor_rows = set()
    for p in props_by_type.get(ti, []):
        rd = Reader(p.Signature.value); cc = rd.byte(); n = rd.uint(); ptype = sig_type(rd)
        if n:
            continue
        getter = setter = None
        for mi, (assoc, sem) in semantics.items():
            if assoc == T.Property.rows.index(p) + 1 if hasattr(T.Property, "rows") else False:
                pass
        # find accessors by name
        for mi in td.MethodList:
            mn = str(mi.row.Name)
            if mn == "get_" + str(p.Name):
                getter = mi
            elif mn == "set_" + str(p.Name):
                setter = mi
        acc = [a for a in (getter, setter) if a is not None]
        if not acc or not any(flag(a.row.Flags, "mdPublic") for a in acc):
            continue
        static = flag(acc[0].row.Flags, "mdStatic")
        for a in acc:
            accessor_rows.add(a.row_index)
        parts = []
        if getter is not None and flag(getter.row.Flags, "mdPublic"):
            parts.append("get { return default(%s); }" % ptype)
        if setter is not None and flag(setter.row.Flags, "mdPublic"):
            parts.append("set { }")
        out.append("\t\tpublic %s%s %s { %s }" % ("static " if static else "", ptype, ident(p.Name), " ".join(parts)))
    # methods
    for mi in td.MethodList:
        mr = mi.row; mf = mr.Flags
        if not flag(mf, "mdPublic") or mi.row_index in accessor_rows:
            continue
        mname = str(mr.Name)
        if mname == ".cctor":
            continue
        gen, ret, ptypes = method_sig(mr.Signature.value)
        params = sorted([p.row for p in mr.ParamList if p.row.Sequence > 0], key=lambda r: r.Sequence)
        pidx = {p.row.Sequence: p.row_index for p in mr.ParamList}
        plist = []
        for i, pt in enumerate(ptypes, start=1):
            pr = next((p for p in params if p.Sequence == i), None)
            pn = ident(pr.Name) if pr is not None and str(pr.Name) else "p%d" % i
            mod = ""
            if pt.startswith("ref "):
                if pr is not None and flag(pr.Flags, "pdOut"):
                    mod = "out "; pt = pt[4:]
                else:
                    mod = "ref "; pt = pt[4:]
            s = "%s%s %s" % (mod, pt, pn)
            if pr is not None and flag(pr.Flags, "pdHasDefault") and pidx.get(i) in consts:
                ct, cv = consts[pidx[i]]
                s += " = " + literal(ct, cv, pt)
            elif pr is not None and flag(pr.Flags, "pdOptional"):
                s += " = default"
            plist.append(s)
        outs = [p.split()[2] if p.startswith("out ") else None for p in plist]
        gp = ("<" + ", ".join("T%d" % i for i in range(gen)) + ">") if gen else ""
        static = "static " if flag(mf, "mdStatic") else ""
        if mname == ".ctor":
            out.append("\t\tpublic %s(%s) { }" % (name, ", ".join(plist)))
        else:
            body = " ".join("%s = default;" % o for o in outs if o)
            out.append("\t\tpublic %s%s %s%s(%s) { %s%s; }" % (static, ret, ident(mname), gp, ", ".join(plist), body + (" " if body else ""), THROW))
        count += 1
    out.append("\t}")
    out.append("}")
out.append("#endif")
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8", newline="\r\n") as fh:
    fh.write("\n".join(out) + "\n")
print("wrote %s (%d members)" % (OUT, count))
