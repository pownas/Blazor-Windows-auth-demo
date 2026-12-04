# Blazor Windows Auth demo

Minimal .NET 10 Blazor Web App som demonstrerar Windows-integrerad SSO, åtkomst
via konfigurerade AD-grupper och ett server-till-server-anrop till ett separat
backend-API.

## Konfiguration

Ändra `AdGroups:Groups` i `appsettings.json` till de AD-grupper som ska få
åtkomst. Gruppnamnet ska vara det fullständiga Windows-kontot som
`WindowsIdentity` kan översätta, till exempel `CONTOSO\BlazorDemoUsers`.
Rollnamnet kan väljas fritt; alla roller i listan tillåts. Användare som inte
är medlem i någon av grupperna nekas sidan.

Ange API:ets HTTPS-basadress i `BackendApi:BaseUrl`. Appen anropar
`GET {BaseUrl}/health`. Backend-API:et måste acceptera en service-to-service
bearer-token. Ange token som `BackendApi__BearerToken` i IIS-applikationens
miljö eller via en säker hemlighetstjänst; lägg aldrig en riktig token i
`appsettings.json` eller i källkod. Om token saknas visas ett tydligt fel i
stället för att anropet görs anonymt.

API-anropet görs från Blazor-servern. Den inloggade Windows-identiteten skickas
inte automatiskt vidare till ett annat DNS-namn. Med bearer-token-modellen
krävs därför ingen Kerberos-delegering. API-ägaren måste utfärda/rotera
service-token och konfigurera API:et att acceptera den.

## Bygg och hosting

Bygg med .NET 10 SDK:

```sh
dotnet build
dotnet publish -c Release -o publish
```

Appen är avsedd att köras på Windows bakom IIS och ASP.NET Core Hosting Bundle
för .NET 10. Skapa en IIS-webbplats för den publicerade appen, välj
applikationspoolen **No Managed Code**, aktivera **Windows Authentication** och
stäng av **Anonymous Authentication**. IIS ansvarar för Windows-autentisering;
appen använder den Windows-identitet som IIS tillhandahåller. Sidan fungerar
inte som en fristående Windows-SSO-värd på Linux/Kestrel.

Använd HTTPS på Blazor-webbplatsen och ett internt DNS-namn som klienter
upplöser till IIS-servern. Klienternas webbläsare måste tillåta automatisk
Windows-inloggning till webbplatsen (vanligen genom att lägga internadressen i
Intranetzonen). För DNS-alias ska IIS/SPN-konfigurationen följa organisationens
Kerberos-policy.

IIS-servern måste kunna slå upp backend-API:ets separata DNS-namn, nå dess
HTTPS-port och lita på TLS-certifikatet. Konfigurera API:ets CORS-policy endast
om API:et även anropas direkt från en webbläsare: den här appens API-anrop är
server-till-server och kräver inte CORS. API:et ska validera bearer-tokenen och
ge appens tjänsteidentitet endast nödvändiga rättigheter.
