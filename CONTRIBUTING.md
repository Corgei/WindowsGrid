# Contributing to WindowsGrid

Thank you for helping. Bug reports, ideas, documentation and code are all welcome.

## Report a bug or suggest a feature

Open an [issue](https://github.com/Corgei/WindowsGrid/issues) and pick a form. Please search existing
issues first. Report security problems as described in [SECURITY.md](SECURITY.md), not in an issue.

## Change the code

1. For anything larger than a small fix, open an issue first so we can agree on the approach.
2. Fork the repository and create a branch from `main`.
3. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then build and test:

   ```powershell
   dotnet build WindowsGrid.slnx
   dotnet test tests/WindowsGrid.Core.Tests
   ```

4. If you changed the gesture, the overlay or window placement, also run the end-to-end test described in
   the [README](README.md#build). It takes over the mouse for about a minute.
5. Open a pull request that says what changed and how you tested it.

## Guidelines

- Keep `WindowsGrid.Core` free of Windows-specific code, so that other platforms can reuse it.
- Add unit tests for changes in `WindowsGrid.Core`.
- Warnings are treated as errors. Follow `.editorconfig`.
- Use English in code, comments, commits and discussions.
- WindowsGrid is an independent implementation. Do not submit code, icons or text taken from WindowGrid
  or from decompiling it.

Contributions are accepted under the license of this repository.
