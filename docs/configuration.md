# JAM.API Configuration Contract

This API uses strict startup validation (`ValidateOnStart`) for required configuration. Invalid or missing values fail startup in all environments.

## Required keys

| Section | Key | Required |
| --- | --- | --- |
| ConnectionStrings | `DefaultConnection` | Yes |
| Security:Jwt | `Audience` | Yes |
| Security:Jwt | `Issuer` | Yes |
| Security:Jwt | `MetadataAddress` | Yes |
| Security:Keycloak | `BaseUrl` | Yes |
| Security:Keycloak | `Realm` | Yes |
| Security:Keycloak | `AdminClientId` | Yes |
| Security:Keycloak | `AdminClientSecret` | Yes |
| Integrations:Stripe | `PublishableKey` | Yes |
| Integrations:Stripe | `SecretKey` | Yes |
| Integrations:Stripe | `WebhookSecret` | Yes |
| Integrations:Stripe | `ReturnUrl` | Yes |
| Ai:OpenAi | `ApiKey` | Yes |
| Ai:OpenAi | `ModelName` | No |
| Cors:AllowedOrigins | `0` | Yes |

## Environment variable mapping

Use double underscores (`__`) for nesting:

1. `ConnectionStrings__DefaultConnection=""`
2. `Security__Jwt__Audience=""`
3. `Security__Jwt__Issuer=""`
4. `Security__Jwt__MetadataAddress=""`
5. `Security__Keycloak__BaseUrl=""`
6. `Security__Keycloak__Realm=""`
7. `Security__Keycloak__AdminClientId=""`
8. `Security__Keycloak__AdminClientSecret=""`
9. `Integrations__Stripe__PublishableKey=""`
10. `Integrations__Stripe__SecretKey=""`
11. `Integrations__Stripe__WebhookSecret=""`
12. `Integrations__Stripe__ReturnUrl=""`
13. `Ai__OpenAi__ApiKey=""`
14. `Ai__OpenAi__ModelName=""`
15. `Cors__AllowedOrigins__0=""`

## Template values

Tracked `appsettings` templates use empty strings for required sensitive values. Startup validation fails until real values are provided via environment variables, user secrets, or deployment configuration.
