# Deploy to Windows / IIS

The site is an ASP.NET Core 8 app hosted in-process by the ASP.NET Core Module. `dotnet publish`
produces the folder and the `web.config`; nothing else is generated on the server.

## Prerequisites (once per server)

1. IIS with the **ASP.NET Core Hosting Bundle 8.0** installed
   (<https://dotnet.microsoft.com/download/dotnet/8.0> → "Hosting Bundle"). Restart IIS afterwards
   (`net stop was /y && net start w3svc`).
2. An application pool with **.NET CLR version = No Managed Code** (the module runs the app).
3. A site bound to your host name (add the HTTPS binding with your certificate; ArvanCloud can
   terminate TLS in front of it as well).

## Publish

From the repository root, after running the ingest tool:

```powershell
dotnet run --project tools/IRI.Maptor.Website.Ingest -- --repo ..\IRI.Japey\external\Maptor --label v2.12.0
dotnet publish src/IRI.Maptor.Website -c Release -o publish
```

`publish/` contains the app, `web.config`, `Content/` (Markdown), `wwwroot/` (CSS, images,
ingested screenshots) and `maptor.version`.

## Deploy

1. Put `app_offline.htm` in the site folder on the server (IIS unloads the app and releases the files).
2. Copy the contents of `publish/` over the site folder.
3. Remove `app_offline.htm`.

Repeat the three steps for every update; there is no database or state on the server.

## Settings

`appsettings.json` → `Site` section: name, GitHub URL, supported cultures. Override on the server
with `appsettings.Production.json` or environment variables (`Site__GitHubUrl=...`).

Logs: the module writes stdout to `logs/stdout` only if `stdoutLogEnabled="true"` is set in
`web.config`; turn it on while diagnosing a failed start, off again afterwards.

## Checks after deploy

- `https://<host>/` redirects to `/en/` or `/fa/` depending on the browser language.
- `https://<host>/fa/` renders right-to-left with the Vazirmatn font.
- The footer shows the Maptor version passed with `--label`.
