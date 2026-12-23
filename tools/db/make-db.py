"""Builds assets/db.db, the empty accounts/schedules database that Yajes Plus copies into
%LOCALAPPDATA%\\YajesPlus\\Data\\SysFiles on first start (%ProgramData%\\YajesPlus\\SysFiles up to 1.0.21).

The schema matches what ProjectCommon.dll (WASender.SqLiteBaseRepository) reads and writes:
Sessions with the isDefault and proxy columns it would otherwise add on the fly, and schedules.
Keep it in sync with SysFilesBootstrap.Schema in YajesPlus/AppFiles.cs.
Run: python3 tools/db/make-db.py
"""
import os, sqlite3

SCHEMA = [
    "CREATE TABLE IF NOT EXISTS Sessions (ID INTEGER PRIMARY KEY AUTOINCREMENT, sessionName TEXT, sesionID TEXT, "
    "isDefault INTEGER, Proxy_Server TEXT, Proxy_Port TEXT, Proxy_UserName TEXT, Proxy_Password TEXT, Proxy_Enabled int)",
    "CREATE TABLE IF NOT EXISTS schedules (Id text, ScheduleName text, JsonString text, day int, year int, month int, "
    "hour int, minutes int, status text, Type text, result text)",
]

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "assets", "db.db")
out = os.path.normpath(out)
if os.path.exists(out):
    os.remove(out)
con = sqlite3.connect(out)
con.execute("PRAGMA page_size=4096")
for sql in SCHEMA:
    con.execute(sql)
con.commit()
con.execute("VACUUM")
con.close()
print("wrote", out, os.path.getsize(out), "bytes")
