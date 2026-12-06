# AGENTS.md | Float Frame Cam

## Mission
Implement the Windows-only native floating webcam player described in `SPEC.md`. Treat its MUST requirements and acceptance criteria as the source of truth. Deliver an actual application, not a static demo or simulated camera. Use .NET 10 LTS, C#, WPF/XAML and Windows MediaCapture/MediaFrameReader unless a documented technical blocker requires reconsideration.

## Project identity and layout
- Product and UI name: **Float Frame Cam**. Code identifier and assembly: `FloatFrameCam`; executable: `FloatFrameCam.exe`.
- Keep two production projects (`src/FloatFrameCam.Core`, `src/FloatFrameCam.App`) and one test project (`tests/FloatFrameCam.Tests`). Group by feature/responsibility, as in SPEC section 5. No extra layers or projects without documented need.
- All distributable executables MUST be placed directly in repository-root `dist/`: `FloatFrameCam.exe`, and `FloatFrameCam-Setup.exe` when built. Package `FloatFrameCam-win-x64.zip` in the same directory. Preserve all runtime dependencies. Never use `artifacts/` or `bin/` as final distribution paths. Ignore `dist/`, `bin/`, `obj/` in Git; store user settings outside dist.

## Workflow
1. Read `SPEC.md` and inspect the current repository/SDK before changing code.
2. Create a concise implementation plan using the phases in section 12. Start with the camera + transparent WPF feasibility spike.
3. Implement in small vertical slices; add AAA xUnit tests for core logic. Run build and tests after each phase when possible.
4. Use explicit stable package versions and lock files. Keep the app offline; no server, webview, login, recording, audio or telemetry.
5. Update `docs/verification.md` with real results (PASS/FAIL/BLOCKED), environment and commands. Never fabricate webcam hardware results, FPS, coverage, screenshots or installer output.
6. Complete README, publish script, installer script and CI. Follow SPEC section 11 for the root `dist/` output contract and verify AC-24/25. Use `SPEC.md` section 13 as the release checklist.

## Coding conventions
- English identifiers; pt-BR UI strings. Idiomatic C#, nullable enabled, short cohesive methods, explicit ownership/disposal and cancellation. Use `Async` suffix for asynchronous APIs. Use small interfaces at system boundaries, constructor injection, MVVM, immutable settings and pure functions for geometry/validation.
- Keep `FloatFrameCam.Core` platform-independent (including JSON persistence with an injected path) and `FloatFrameCam.App` responsible for Windows/WPF. Organize code by responsibility; do not add layers, abstractions or dependencies without need.
- Capture uses real webcam frames, latest-frame bounded delivery, no unbounded UI queue, no microphone. Stop/cleanup on pause, hide, lock, suspend and exit. Never switch cameras silently after a chosen camera fails. Do not allow stale callbacks to restore the preview after stop.
- Keep effects separate from changing video frames, preserve visual center, validate settings, and never mix DIP and physical pixels without conversion.
- Apply changes immediately; persist valid settings atomically; preserve privacy pause. No destructive repository commands, external publishing or global environment changes without authorization.

## Verification commands (Windows PowerShell)

```powershell
dotnet restore .\FloatFrameCam.slnx
dotnet build .\FloatFrameCam.slnx -c Release --no-restore
dotnet test .\FloatFrameCam.slnx -c Release --no-build
dotnet publish .\src\FloatFrameCam.App\FloatFrameCam.App.csproj -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -p:PublishSingleFile=false -o .\dist
```

Run `./scripts/publish.ps1` for the complete release, including the portable ZIP and installer when available. Resolve the repository root from the script location, validate/clean only generated output safely, fail fast, and exclude generated packages from portable ZIP/installer inputs. Adjust solution extension if needed. If Windows, a compatible SDK, a camera or Inno Setup is unavailable, complete feasible work and report exact blockers; cross-build or fake unit tests do not validate real Windows capture. Provide commands to reproduce remaining checks. Do not claim the application is release-ready until MUST criteria are validated.
