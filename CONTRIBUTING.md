# Contributing to WindowsGrid

Thank you for helping. Bug reports, ideas, documentation and code are all welcome.

## Report a bug or suggest a feature

Open an [issue](https://github.com/Corgei/WindowsGrid/issues) and pick a form, in English or
Vietnamese. Please search existing issues first. For questions and early ideas, use
[Discussions](https://github.com/Corgei/WindowsGrid/discussions).
Report security problems as described in [SECURITY.md](SECURITY.md), not in an issue.

## Change the code

1. For anything larger than a small fix, open an issue first so we can agree on the approach.
2. Fork the repository and create a branch from `main`.
3. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then build and test:

   ```powershell
   dotnet build WindowsGrid.slnx
   dotnet test tests/WindowsGrid.Core.Tests
   ```

4. If you changed the gesture, the overlay or window placement, also run the end-to-end test described in
   the [README](README.md#build). It takes over the mouse for about two minutes.
5. Open a pull request that says what changed and how you tested it.

## Translate the interface

The English texts are in `src/WindowsGrid.Core/Strings.resx`. Each translation is a file beside it, such as
`Strings.vi.resx` for Vietnamese.

1. Copy `Strings.resx` to `Strings.<language>.resx` and translate the values. Keep the names and
   placeholders such as `{0}`. An underscore marks the access key of a label.
2. Add the language to `Strings.Languages` in `Strings.cs`.
3. Run the unit tests. They report missing texts and placeholders.

`README.vi.md` is the Vietnamese version of `README.md`. `README.md` is the main one, so change it first.

## Guidelines

- Keep `WindowsGrid.Core` free of Windows-specific code, so that other platforms can reuse it.
- Add unit tests for changes in `WindowsGrid.Core`.
- Warnings are treated as errors. Follow `.editorconfig`.
- Use English in code, comments, commits and discussions. Translations and the Vietnamese issue
  forms are the only exceptions.
- WindowsGrid is an independent implementation. Do not submit code, icons or text taken from WindowGrid
  or from decompiling it.

Contributions are accepted under the license of this repository.
