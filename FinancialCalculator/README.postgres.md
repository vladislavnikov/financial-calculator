# PostgreSQL setup (Identity: register/login)

This app uses ASP.NET Core Identity, backed by EF Core. The DB connection is configured via `ConnectionStrings:DefaultConnection`.

## Use an existing Postgres server

Set the connection string via environment variable:

- Windows PowerShell:

```powershell
$env:ConnectionStrings__DefaultConnection="Host=YOUR_HOST;Port=5432;Database=financial_calculator;Username=fc_user;Password=YOUR_PASSWORD"
```

Then run:

```bash
dotnet tool run dotnet-ef database update
```


