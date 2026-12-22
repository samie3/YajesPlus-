# CRM rule checks

Checks the pure CRM rules in `YajesPlus/Crm/CrmLogic.cs` (lead score, filters, stages, tags, phone matching, follow-up dates).
Needs only the .NET 8 SDK and runs on any OS:

```
dotnet run --project tools/crm-tests
```

Exit code 0 means every check passed.
