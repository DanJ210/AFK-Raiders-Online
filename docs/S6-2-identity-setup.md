# S6-2 identity setup checklist — draft

**Not deployment approval.** S6-2 is incomplete; see
[the report](S6-2-report.md) for outstanding provider, proxy and security
verification. Do not enter credentials in source files or commit them.

## Microsoft Entra

- [ ] Create an app registration in the intended Entra tenant. Choose the
      supported account types for the intended Microsoft audience, including
      personal Microsoft accounts if they should be able to sign in.
- [ ] Add these **Web** redirect URIs, replacing the host placeholder with the
      actual approved Container Apps hostname:
  - `https://localhost:5173/signin-microsoft`
  - `https://<container-app-host>/signin-microsoft`
- [ ] Create a client secret; record its expiry and arrange rotation in the
      approved secret store. Supply the application/client ID and secret as
      `Identity:Microsoft:ClientId` and `Identity:Microsoft:ClientSecret`.

## Google

- [ ] Configure the OAuth consent screen and, while in testing mode, add
      approved test users. Configure publication and verification as needed
      for the intended audience.
- [ ] Create an OAuth client of type **Web application**, with:
  - authorized JavaScript origins `https://localhost:5173` and
    `https://<container-app-host>`;
  - redirect URIs `https://localhost:5173/signin-google` and
    `https://<container-app-host>/signin-google`.
- [ ] Supply the client ID and secret as `Identity:Google:ClientId` and
      `Identity:Google:ClientSecret`; plan secret rotation.

## Local and hosted configuration

- [ ] Follow the HTTPS local startup instructions in [README](../README.md).
      Set `Identity:PublicOrigin` to `https://localhost:5173` for Vite.
- [ ] Use .NET user-secrets or environment-backed secret configuration for
      local provider credentials. Never paste secrets into a document,
      appsettings file, source control, or chat.
- [ ] For an approved Azure deployment, use the actual HTTPS Container Apps
      origin as `Identity:PublicOrigin` and inject credentials from the
      approved Key Vault-backed configuration. The hostname and registrations
      are operator inputs, not values committed here.
- [ ] Before enabling hosted sign-in, establish and test a trusted TLS proxy
      configuration. Container Apps commonly terminates TLS before forwarding
      to the container. `Identity:TrustedProxies` is an indexed list of
      trusted proxy IP addresses; `Identity:TrustedProxyNetworks` is an
      indexed list of trusted CIDR ranges. Configure only verified ingress
      addresses/ranges, restrict direct access to the app, and verify the
      actual Container Apps hop before use. Unrestricted `/0` ranges are
      rejected. With neither list configured, forwarded headers are not used.
      Only the forwarded protocol is processed, and only from a configured
      peer. Do not trust client-supplied forwarding headers.
- [ ] Verify both complete provider flows, rejection of incorrect callback
      and issuer values, separate accounts per provider, account deletion and
      revocation, and the final approved age text. Obtain designer/legal review.
- [ ] Keep one replica. In-memory sessions, accounts, and raid results do not
      survive restart; durable storage and recovery are not part of this slice.
