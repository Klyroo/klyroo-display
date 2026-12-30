# Contributing to klyroo-display

Thanks for helping build Klyroo. This guide takes you from a fresh clone to a merged pull request: what kind of help is most useful, how to get a working build, where the code lives, and what a reviewer looks for. Klyroo is a family of independent repositories, each with its own issues, tests, versions and releases, so a change usually belongs to exactly one of them. This one is **Klyroo.Display**: the code and secret blocks, the file list and file preview, and the audio and video players.

## Ways to contribute

You do not need to write C# to make a difference here, and none of these needs permission first:

| Contribution | Where to start | Good to know |
| :--- | :--- | :--- |
| Fix a small, well-scoped problem | Issues labelled [good first issue](https://github.com/Klyroo/klyroo-display/issues?q=is%3Aopen+label%3A%22good+first+issue%22) | Each one names the files involved and how to check the result. Comment on it to say you are taking it. |
| Review a translation | `src/Klyroo.Display/Localization` | Only `en`, `fr` and `de` are listed in `DisplayLocales.ReviewedCodes`; the other sets are drafts. A native speaker's review of one `DisplayLocales.<Language>.cs` file, and adding its code to that list, is a complete pull request. |
| Improve the docs | `README.md` and `docs/` | Every page of [display.klyroo.xyz](https://display.klyroo.xyz/) links to its source with "Edit this page". A clearer sentence, a missing step or a fixed example all count. |
| Add a test | `tests/Klyroo.Display.Tests` (bUnit and xUnit) and `tests/Klyroo.Display.Maui.Tests` | A test that pins down a behavior the docs promise but no test checks is always welcome. |
| Bring the native MAUI controls closer to Blazor | `src/Klyroo.Display.Maui` | Its [README](src/Klyroo.Display.Maui/README.md) lists the differences from the Blazor components. Some are web concepts on purpose; a missing parameter or a different behavior is a good issue to open, then fix. |
| Help someone else | [Discord](https://klyroo.xyz/discord/), [Discussions](https://github.com/Klyroo/klyroo-display/discussions) and open issues | Reproducing a reported bug, or answering a question you know the answer to, saves a maintainer time. |

For anything larger than a bug fix (a new component, a new parameter, a new language for the highlighter, a change of behavior), open an issue or a discussion first so the design is agreed before you write code. That conversation avoids a pull request that cannot be merged as written.

## Your first pull request

1. **Clone the repository next to its siblings.** Projects reference other Klyroo repositories by relative path (`../klyroo-ui`), and CI checks out the siblings the same way, so the simplest setup is the whole family in one folder:

   ```bash
   mkdir klyroo && cd klyroo
   for r in ui query db table form dashboard display spreadsheet guides agent hotkey stack; do
     git clone https://github.com/klyroo/klyroo-$r.git
   done
   cd klyroo-display
   ```

   Only `klyroo-ui` is needed to build this repository, and `klyroo-stack` to preview the documentation site. Fork `klyroo-display` on GitHub first if you do not have write access, and clone your fork in its place.

2. **Install the .NET 11 SDK.** `global.json` pins 11.0.100 and rolls forward to a newer major. Install it from [dot.net](https://dot.net). The libraries also target `net10.0`, and CI installs the .NET 10 SDK next to it.

3. **Build and run the tests** to confirm your setup before you change anything:

   ```bash
   dotnet build Klyroo.Display.slnx -c Release
   dotnet test Klyroo.Display.slnx -c Release --no-build
   ```

4. **Branch, change, test.** Name the branch after the change (`fix/file-list-badge`, `docs/play-limit-example`), make the change with a test, and run the tests again.

5. **Format and open the pull request.** Run `dotnet format Klyroo.Display.slnx --include src/ tests/` on the files you touched, push, and open a pull request against `main`. The template lists what the reviewer will check.

## How the code is organised

```mermaid
flowchart LR
    DC["Klyroo.Display.Core<br/>highlighter, file kinds, CSV, preview state"] --> D["Klyroo.Display<br/>Blazor components"]
    UI["Klyroo.UI<br/>(klyroo-ui)"] --> D
    DC --> DM["Klyroo.Display.Maui<br/>native MAUI controls"]
    UIM["Klyroo.UI.Maui<br/>(klyroo-ui)"] --> DM
```

`Klyroo.Display.Core` has no dependency at all and is checked by the NativeAOT and trimming analyzers in CI, so code there must not use reflection that the trimmer cannot see. `Klyroo.Display` holds the Blazor components and depends on Klyroo.UI for the theming and the base components. `Klyroo.Display.Maui` draws the same components as native controls over the core and `Klyroo.UI.Maui`.

| Path | What lives there |
| :--- | :--- |
| `src/Klyroo.Display.Core/Highlighting` | `CodeHighlighter`, `CodeLanguage`, `CodeToken` and `CodeLineRange`, and the hand-written lexers, built on the `Lexer` base class of `LexerBase.cs`: C# and JavaScript/TypeScript in `CLikeLexers.cs`, JSON, HTML/XML and CSS/SCSS/Less in `MarkupLexers.cs`, SQL, Python, Bash and YAML in `ScriptLexers.cs`. |
| `src/Klyroo.Display.Core/FilePreviewService.cs`, `FilePreviewModels.cs` | The preview state (`Open`, `OpenGallery`, navigation), kind detection, the CSV parser, size formatting, the `SafeUrl` check, and `FilePreviewFile` and `FilePreviewOptions`. |
| `src/Klyroo.Display.Core/MediaModels.cs` | The models of the players: controls, preload, video tracks and progress. |
| `src/Klyroo.Display/Kly*.razor`, `Kly*.razor.cs` | The components: `KlyCodeBlock`, `KlySecretBlock`, `KlyFileList`, `KlyFilePreviewProvider`, `KlyAudioPlayer` and `KlyVideoPlayer`. |
| `src/Klyroo.Display/Theming/DisplayThemes.cs`, `src/Klyroo.Display/*Ui.cs`, `src/Klyroo.Display/KlyrooDisplayOptions.cs` | The default classes of every slot, the `CodeBlockUi`, `SecretBlockUi` and `FileListUi` records for one instance, and the options `AddKlyrooDisplay` configures. |
| `src/Klyroo.Display/DisplayTexts.cs`, `Localization` | Every built-in text, and one `DisplayTexts` set per locale in `DisplayLocales.<Language>.cs`, with the reviewed codes in `DisplayLocales.cs`. |
| `src/Klyroo.Display/wwwroot` | `klyroo-display-media.js` and `klyroo-display.css` (see below). |
| `build/build-css.sh` | Regenerates `klyroo-display.css` from the sources with the Tailwind CLI (see [The stylesheet](#the-stylesheet-and-the-media-module)). |
| `src/Klyroo.Display.Maui` | The native .NET MAUI controls, with its own [README](src/Klyroo.Display.Maui/README.md). It needs the MAUI workload and is not in `Klyroo.Display.slnx`. |
| `tests/Klyroo.Display.Tests` | bUnit tests of the components and xUnit tests of the core. |
| `tests/Klyroo.Display.Maui.Tests` | xUnit tests of the native controls on the plain `net11.0` target, with no device. Not in `Klyroo.Display.slnx`. |
| `examples/FilePreviewCoreExample` | A console app that uses `Klyroo.Display.Core` alone, also published with NativeAOT (see [Platforms](docs/platforms.md#nativeaot-and-trimming)). |
| `skills/klyroo-display/SKILL.md` | The instructions an AI coding agent reads to use the library. It names parameters and types, so a change to a public API usually needs a line there too. |
| `docs/` | The pages of [display.klyroo.xyz](https://display.klyroo.xyz/). `docs/api-reference.md`, `docs/components.md` and `docs/components/` are generated: do not edit them by hand. |

[Concepts](docs/concepts.md) explains how the blocks, the file preview flow and the players work, and is the best page to read before a change to one of them.

## Build, test, format

```bash
dotnet build Klyroo.Display.slnx -c Release
dotnet test Klyroo.Display.slnx -c Release --no-build
node --test tests/js/*.test.mjs                           # the focus trap of the file preview
dotnet format Klyroo.Display.slnx --include src/ tests/   # fix formatting of the files you touched
```

The build treats warnings as errors and nullable reference types are enabled everywhere: fix a warning instead of suppressing it, and justify any `#pragma` or `[SuppressMessage]` in the code. CI reports formatting differences but does not fail on them yet, so formatting the files you touched keeps that report from growing.

## The native MAUI controls

`src/Klyroo.Display.Maui` and its tests are built by `.github/workflows/maui.yml`, not by the main CI. To build them locally you need the MAUI workload (`dotnet workload install maui-android` on Linux) and the sibling `klyroo-ui`:

```bash
dotnet build src/Klyroo.Display.Maui -f net11.0-android
dotnet test --project tests/Klyroo.Display.Maui.Tests
```

The controls keep the type names of the Blazor components in the namespace `Klyroo.Display.Maui`. When you change a Blazor component that a native control mirrors, check whether the native control needs the same change, and say in the pull request if you left it for later.

## The stylesheet and the media module

- `src/Klyroo.Display/wwwroot/klyroo-display.css` is generated: the Tailwind CSS v4 theme variables and the utility classes that the sources of `src/Klyroo.Display` use, so an app needs no Tailwind build of its own. Do not edit it by hand. When your change adds or removes a utility class, run `build/build-css.sh` and commit the stylesheet with the change. The script compiles with the Tailwind CLI 4.3.5 that the Klyroo.UI build caches under `~/.klyroo/tailwind/` (building the documentation site fetches it), and its header explains how to point it at another binary.
- `src/Klyroo.Display/wwwroot/klyroo-display-media.js` is readable source: it drives the media element of the players and the focus trap of the file preview. Edit it directly and keep its exports. `tests/js` covers the frame of the preview with fake elements, and the bUnit tests only stub the module, so describe in the pull request how you checked a change in a browser.

## Documentation site

`README.md` and the pages of `docs/` are published as a site at https://display.klyroo.xyz/ by `.github/workflows/docs.yml`, on every push to `main` that touches them. The site reads the files as they are (the title of a page is its first heading), so edit the Markdown. What the Markdown cannot say is in `docs/site.yml`: the title and tagline of the home page, the install command, the NuGet packages linked from the header, the order and grouping of the pages and the accent color. The site itself is built from the klyroo-stack repository (`docs-site/`, whose README lists every setting).

`docs/components.md`, the pages in `docs/components/` and the navigation between the `generated components navigation` markers of `docs/site.yml` are written by `build/Klyroo.Stack.DocsBundle --component-pages` in klyroo-stack, from the same bundle as the MCP documentation server: fix an example or a parameter description there, not in this repository.

A few rules keep the README and the site in agreement:

- The site does not render raw HTML, so write plain Markdown.
- The home page reads the `Features` list, the `Packages` table and the `Klyroo ecosystem` table of the README: keep their headings and their shape.
- A line made only of linked images (the badges, the screenshot, the contributors) is shown on GitHub and left out of the site, which has its own header and demonstration.
- Images use absolute `https://` addresses, and an image stored in the repository is linked through `https://raw.githubusercontent.com/...`: the site does not serve files from the repository.

Preview it from the folder that holds this repository, `klyroo-stack` and `klyroo-ui`:

```bash
dotnet run -c Release --project klyroo-stack/docs-site/Klyroo.Docs.Site -- --repo klyroo-display   # http://localhost:5000/
```

The build of the site stops on a link, an anchor or a file that leads nowhere, so a link to another page of `docs/` or to a file of the repository has to be right.

## Workflow

1. **Discuss first** for anything larger than a bug fix: open an issue (or comment on an existing one) so the design is agreed before you write code.
2. **Fork and branch** from `main`. Name the branch after the change: `feat/<short-topic>`, `fix/<short-topic>`, `docs/<short-topic>`, `refactor/...`, `test/...`, `ci/...` or `chore/...`.
3. **Commit** with [Conventional Commits](https://www.conventionalcommits.org/):

   ```text
   <type>(<optional scope>): <summary in the imperative, lower case, no period>

   <body: what and why, wrapped at 100 columns>

   BREAKING CHANGE: <what breaks and how to migrate>   # only when it applies
   ```

   Types: `feat`, `fix`, `docs`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`. A `!` after the type (`feat!:`) or a `BREAKING CHANGE:` footer marks a breaking change.
4. **Open a pull request** against `main` and fill in the template. A draft pull request is a good way to ask for early feedback on a direction.

## What a pull request needs

- **One concern per pull request.** Unrelated refactors or reformatting go in their own pull request.
- **Tests.** A bug fix comes with a test that fails without it; a feature comes with tests of its public behavior. Never delete or disable a test to make a build pass: fix the cause, or explain in the pull request why the test was wrong.
- **Public API.** Every public type and member has XML documentation. A change to a public API is called out in the pull request; a breaking one needs a `BREAKING CHANGE:` footer and an entry in `CHANGELOG.md`.
- **Documentation.** Update `README.md` and `docs/` when behavior or usage changes. Examples must compile against the real API: never document an API that does not exist.
- **Changelog.** Add a line under `## [Unreleased]` in `CHANGELOG.md` for any user-visible change.
- **CI is green**: restore, build, tests, NativeAOT/trimming analyzers where they apply, and packaging.

## Review

A maintainer reviews every pull request. Expect questions about the public API, render modes (Static SSR, Interactive Server, WebAssembly, MAUI Blazor Hybrid), accessibility and NativeAOT compatibility: they are the places where a change that works in one app can break another. At least one maintainer approval and a green CI are required; the pull request is squash-merged, so its title must be a valid Conventional Commit. If a review asks for changes, push new commits to the same branch rather than force-pushing, so the reviewer can see what changed since their last pass.

## Versioning and releases

Klyroo.Display follows [Semantic Versioning](https://semver.org/). While the version is `0.x`, minor versions may contain breaking changes, always listed in the changelog. [Versioning and migration](https://github.com/Klyroo/klyroo-stack/blob/main/docs/versioning.md) has the full policy: what the promise covers and how an API is removed. The version lives in `build/Version.props` (`VersionPrefix` / `VersionSuffix`) and is the same in the twelve Klyroo repositories, which release together. Maintainers release by bumping it in each of them, moving the `Unreleased` changelog entries under the new version, and running `build/tag-release.sh` from klyroo-stack: it checks that every repository is clean, on an up-to-date `main`, at that version and with a changelog section for it, then `--tag` creates the `v<version>` tags without pushing them. Pushing the tags starts the release workflows. Each one waits for the same tag in the sibling repositories and builds them at that tag, checks that the tag matches the version, builds, tests, packs, and waits for approval before publishing to NuGet and creating the GitHub Release.

## Issues

- **Bug**: use the bug template, with the package version, the render mode or platform, and a minimal reproduction.
- **Feature**: use the feature template and describe the problem before the solution.
- **Documentation**: use the documentation template, with the page and what is wrong or missing.
- **Security**: never in a public issue; follow [SECURITY.md](./SECURITY.md).
- **Question**: ask on [Discord](https://klyroo.xyz/discord/) for a quick answer, or in [GitHub Discussions](https://github.com/Klyroo/klyroo-display/discussions) when the answer should stay findable.

## Recognition

Once your first pull request is merged, your name appears in the [contributor graph](https://github.com/Klyroo/klyroo-display/graphs/contributors) of the repository, and in the contributors image of the README the next time contrib.rocks refreshes it.

By contributing you agree that your contribution is licensed under the [MIT License](./LICENSE) and that you follow the [Code of Conduct](./CODE_OF_CONDUCT.md).
