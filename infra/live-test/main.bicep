targetScope = 'resourceGroup'

@description('Azure region. All resources in OPS-1 use the resource group location by default.')
param location string = resourceGroup().location

@description('Existing or new resource group is selected by the deployment command; this template does not create a resource group.')
@minLength(1)
param appServicePlanName string

@minLength(1)
param appServiceName string

@description('Microsoft Entra tenant that owns the Easy Auth application and allowed users.')
@minLength(1)
param entraTenantId string

@description('Application (client) ID for the App Service Easy Auth registration.')
@minLength(1)
param entraClientId string

@description('Easy Auth application client secret. Supply it securely at provisioning time; it is never output.')
@secure()
param entraClientSecret string

@description('Microsoft Entra user or application identity object IDs allowed to enter the live-test site.')
@minLength(1)
param entraAllowedPrincipalObjectIds array

@allowed([
  'B1'
  'B2'
  'B3'
  'S1'
])
param appServicePlanSku string = 'B1'

var tags = {
  application: 'AFK Raiders Online'
  environment: 'live-test'
  state: 'volatile-in-memory'
}

module appServicePlan 'br/public:avm/res/web/serverfarm:0.7.1' = {
  name: 'live-test-app-service-plan'
  params: {
    name: appServicePlanName
    location: location
    kind: 'linux'
    reserved: true
    skuName: appServicePlanSku
    skuCapacity: 1
    zoneRedundant: false
    tags: tags
  }
}

module webApp 'br/public:avm/res/web/site:0.24.1' = {
  name: 'live-test-web-app'
  params: {
    name: appServiceName
    location: location
    kind: 'app,linux'
    serverFarmResourceId: appServicePlan.outputs.resourceId
    clientAffinityEnabled: true
    httpsOnly: true
    siteConfig: {
      alwaysOn: true
      http20Enabled: true
      linuxFxVersion: 'DOTNETCORE|10.0'
      minTlsVersion: '1.2'
      webSocketsEnabled: true
    }
    configs: [
      {
        name: 'appsettings'
        properties: {
          ASPNETCORE_ENVIRONMENT: 'LiveTesting'
          LiveTesting__Enabled: 'true'
          MICROSOFT_PROVIDER_AUTHENTICATION_SECRET: entraClientSecret
        }
      }
      {
        name: 'authsettingsV2'
        properties: {
          platform: {
            enabled: true
            runtimeVersion: '~1'
          }
          globalValidation: {
            requireAuthentication: true
            unauthenticatedClientAction: 'RedirectToLoginPage'
          }
          httpSettings: {
            requireHttps: true
            routes: {
              apiPrefix: '/.auth'
            }
          }
          identityProviders: {
            azureActiveDirectory: {
              enabled: true
              registration: {
                clientId: entraClientId
                clientSecretSettingName: 'MICROSOFT_PROVIDER_AUTHENTICATION_SECRET'
                openIdIssuer: '${environment().authentication.loginEndpoint}${entraTenantId}/v2.0'
              }
              validation: {
                allowedAudiences: [
                  entraClientId
                  'api://${entraClientId}'
                ]
                defaultAuthorizationPolicy: {
                  allowedPrincipals: {
                    identities: entraAllowedPrincipalObjectIds
                  }
                }
              }
            }
          }
          login: {
            cookieExpiration: {
              convention: 'FixedTime'
              timeToExpiration: '08:00:00'
            }
            tokenStore: {
              enabled: false
            }
          }
        }
      }
    ]
    tags: tags
  }
}

output appServiceName string = webApp.outputs.name
output defaultHostName string = webApp.outputs.defaultHostname
output appServicePlanName string = appServicePlan.outputs.name
