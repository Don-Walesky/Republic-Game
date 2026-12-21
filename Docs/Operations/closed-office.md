# Republic closed office playtest

This is an invitation-only, single-process playtest. No public registration or real user data. One ASP.NET process owns the world file. Never share the same directory with the legacy TCP host or a second replica. Use a private deployment and a separate state directory from production. The server never starts the TCP listener.

## Local build and tests

Run from repository root with .NET 8, Node 26 and Godot 4.7.2 including a working Web single-threaded extension template. Use dotnet build Republic.sln -c Release followed by dotnet test Republic.sln -c Release --no-build. Run node Tools/test-office.mjs 20261221. REPUBLIC_DOTNET optionally selects a specific dotnet executable. This creates an isolated temporary world and terminates its own server mid-run. It checks five active clients, repeated commands, forged ownership fields, cross-origin requests, an authenticated clock socket, country isolation, funded relief, crash restart, sign-in and revocation. It does not establish VM capacity. Run dotnet test -c Release --no-build --filter FullyQualifiedName~LivingWorldBalanceTests --logger "console;verbosity=detailed" for the paired 40-quarter tariff scenarios. The model updates trade, prices and approval. It does not settle a complete fiscal year or forecast real prices.

Build the ARM release with Tools/Build-ClosedTest.ps1 -Godot PATH_TO_GODOT_CONSOLE. Inspect the import and export output for script errors even on exit code zero. The Web preset uses Compatibility, no threads and the extension-capable template. Both WASM files must be served as application/wasm. Default Godot assets and the main desktop entry are retained. The web branch of Auth loads a focused online presidential agenda. Desktop onboarding and the other local-file ministries are outside this online slice.

For a local session set REPUBLIC_DATA to an absolute private directory outside the web root. Run dotnet src/Republic.Server/bin/Release/net8.0/Republic.Server.dll invite player1 "Republic of Nera" while stopped. Capture the randomly generated key privately. Only its password hash is retained. Set ASPNETCORE_ENVIRONMENT=Development, ASPNETCORE_URLS and REPUBLIC_ORIGIN to http://127.0.0.1:5080 and ASPNETCORE_WEBROOT to the absolute exported Web folder. Start the same DLL without invite arguments. Never use this HTTP development mode on a public interface.

## Ubuntu ARM64 preparation

1. Install the Ubuntu runtime prerequisites for .NET 8, Caddy, curl and tar. Create a dedicated non-login republic user and group. Create /var/lib/republic owned by that account with mode 0700. Extract artifacts/republic-linux-arm64.tgz into a new root-owned /opt/republic/releases/RELEASE directory. Set Republic.Server, backup.sh and arm64/activate.sh executable. Host binaries must be extracted on a filesystem that permits execution.
2. Set REPUBLIC_ORIGIN=https://your-hostname in /etc/republic.env. Configure Caddy's REPUBLIC_DOMAIN with the same hostname and use arm64/Caddyfile. Validate before reloading Caddy. Permit HTTPS and HTTP for certificate issuance and restrict SSH access. Keep Kestrel on loopback. The proxy handles TLS and WebSocket upgrades. The application rate limit currently sees a shared proxy address, so keep the group small.
3. Install the supplied service and timer units in /etc/systemd/system and run systemctl daemon-reload. Stop the service for roster changes. As the republic account, set REPUBLIC_DATA=/var/lib/republic and run the release executable with invite LOGIN "Nation name" once per tester. Keep keys out of logs and shell history. Losing a key requires operator-managed replacement. Do not delete a player record to change its key.
4. Run arm64/activate.sh RELEASE as administrator. It changes the current symlink, restarts the service and checks /health. Enable republic.service and enable and start republic-backup.timer. Check journalctl -u republic, systemd-cgtop, free space and HTTPS from outside the VM. Verify a full login, decision, reconnect and restart before inviting testers.
5. Take a backup before changing releases. Transfer protected archives off-host and set retention according to available storage. The daily timer alone does not provide off-host protection. Run activate.sh with the previous release to roll back binaries. For recovery stop the service, preserve the failed state directory, extract a verified matching world.sav and players.json into an isolated directory and validate ownership before restoring both files together. Never replace a live world file. Test a restore before accepting real playtest data.

## Security, clock and gameplay boundaries

The roster maps one stable ID to one country. Authentication uses ASP.NET Identity PasswordHasher and an opaque random HttpOnly SameSite Strict cookie. HTTPS is required outside loopback development. Sessions expire after four hours and are held in memory. Logout, sign-in replacement and restart invalidate sessions. A same-origin check covers POST and WebSocket handshakes. No browser command accepts a player ID, country ID, effect or amount. Office ownership and party authority are checked at execution. GET /api/office returns an allowlisted projection. POST /api/decision returns a durable receipt or conflict. The Godot client polls every five seconds. /api/clock offers an authenticated read-only WebSocket for tick updates.

The closed world starts at midnight WAT on the first provisioning day, retained in the save. One tick equals one second. This is a private playtest epoch independent of the public launch date. Restart catches up the clock and evaluates current conditions. It does not replay every economic cycle. For equal starting conditions each invite starts in office with R100M, 15 million residents and 38 approval. Auctioning extraction rights lowers approval to 33 and triggers unrest. Funding public aid spends R50M and adds 15 approval points. Nationalization opens a legislative follow-up instead. The browser currently handles civil unrest only. Additional crisis responses require country-specific inputs and funding.

## Strength model

All six categories contribute equally. Founding values are provisional until a fiscal report, yield, account opening, story receipt, security assessment, recognized relation or agreement exists. Avoid comparing provisional scores in rankings. The operating economic score weights output per resident 40%, debt sustainability 25%, price stability 20% and export coverage 15%. Health and education each contribute 40% of human capital, with output per resident as the remaining 20% productivity proxy. Output saturates at R50,000 per resident. GDP and debt are matched by scale. Price stability peaks at three percentage points inflation. Infrastructure and state capacity retain the existing inputs.

Diplomacy weights five recognized partners at 25%, three distinct cooperating partners at 35% and three with completed agreements at 40%. Duplicate treaties with a partner cannot inflate its contribution. Readiness scales the military score using 40% equipment per service member, 30% infrastructure as a logistics proxy and 30% debt-adjusted annualized funding up to 2% GDP. Funding is allocated budget, not audited expenditure. Persistent bilateral reputation and actual logistics utilization remain future inputs. These playtest thresholds are balance assumptions.

## Validation record

Windows Release build completed with zero warnings and errors. The local suite passed 1,018 tests with zero failures or skips. The five-player loopback runs used Node 26.13 with seed 20261221 on x64 ASP.NET 10 roll-forward and seed 20261222 on x86 ASP.NET 8. Both passed the crash and isolation checks. Decision batches took 85 ms and 191 ms respectively. These are whole-batch samples on the development PC, not latency percentiles or VM capacity tests.

| Seed | Base tariff | Q40 inflation | Approval | Annualized trade balance |
| --- | --- | --- | --- | --- |
| 20261221 | 5% | 2.4% | 68.5 | R6,473,600,000 |
| 20261221 | 35% | 3.6% | 68.5 | R11,513,600,000 |
| 20261222 | 5% | 2.4% | 68.5 | R6,339,200,000 |
| 20261222 | 35% | 3.6% | 68.5 | R11,379,200,000 |

The higher tariff raised measured trade balance by R5.04 billion in both runs without reducing approval. The current model reduces imports but leaves approval unchanged below its inflation threshold. Test access to imported inputs, cost of living and foreign responses before recommending a balance change. The test varies the tariff by up to one point per quarter and checks repeatability, inflation, approval, capacity, strength and the absence of treasury deposits from estimates alone.

Godot 4.7.2 exported a WebGL 2 Compatibility build. Chrome loaded the exported game pack, both WASM modules and an authenticated agenda. The archive contains the self-contained ELF AArch64 server, web client, systemd units, Caddy configuration and operating scripts. No cloud resources have been created. Native Ubuntu execution, reverse proxy routing, automatic recovery, scheduled backup and restore remain staging checks.
