# Phase 2 Verification

## Goal

Verify Monaco Editor + WebView2 bridge.

## Expected behavior

1. App launches.
2. Monaco Editor appears.
3. Initial markdown sample is loaded.
4. Status bar shows `Editor Ready: True`.
5. Typing in Monaco changes `Dirty` to `True`.
6. Moving the cursor updates line/column in the status bar.
7. No exceptions appear in the app.
8. `dotnet build` has 0 errors and 0 warnings.
9. `dotnet test` passes.

## Commands

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.Tests/MarkableNote.Tests.csproj --verbosity normal
dotnet run --project MarkableNote/MarkableNote.csproj
```
