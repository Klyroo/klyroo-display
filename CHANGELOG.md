# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Klyroo.Display.Maui: `DisplayLocales` holds the 12 sets of texts of the Blazor package, with the texts only the native controls have (English and French reviewed, the others drafts), and `Resolve(culture)` picks one.
- `PdfFrameOptions`: the `sandbox`, `referrerpolicy` and `allow` attributes of the `iframe` in which `KlyFilePreviewProvider` shows a PDF, for the app in `KlyrooDisplayOptions.PdfFrame` and for one provider with the new `PdfFrame` parameter (which wins). `Sandbox` is off by default, because the PDF viewer of Chrome refuses any sandboxed frame ("This page has been blocked by Chrome") and the one of Firefox needs `allow-scripts allow-same-origin`; set it for a viewer page of your own. A new guide, [Display untrusted files](docs/guides.md#display-untrusted-files), shows the one line that turns on the Markdown sanitizer for the app and why, and the headers that make a user's file safe to show (another origin, `Content-Type` and `nosniff`, `Content-Security-Policy: sandbox` on the file, which the viewers of Chrome and Firefox accept, `Content-Disposition: inline`, `frame-src`).

### Changed

- **Behavior change (Klyroo.Display.Maui):** `DisplayTexts.Current` follows the UI culture of the app (`CultureInfo.CurrentUICulture`) until the app sets it, like the texts of the other native packages, instead of being English. To keep English: `DisplayTexts.Current = DisplayLocales.En`.
- The `iframe` of a PDF in `KlyFilePreviewProvider` has `referrerpolicy="no-referrer"` and `allow="camera 'none'; microphone 'none'; geolocation 'none'; display-capture 'none'"`: the request for the file no longer sends the address of the page as `Referer`, and a file served from your origin no longer gets the camera, microphone, location and screen capture permissions of your page. The viewers of Chrome and Firefox show the PDF as before. A file host that checks the `Referer` (hotlink protection) refuses the file now: set `d.PdfFrame.ReferrerPolicy = null` in `AddKlyrooDisplay` to send it again. Its `title` falls back to `PDF` when the file name is blank.
- **Breaking:** `KlyDisplay` is removed, and Klyroo.Display is refocused on rich content: code, file preview and media. `KlyDisplay` was one component with a `Kind` and the union of every block's parameters; the read-only blocks are now distinct typed components in Klyroo.UI, so a parameter belongs to one component and a closed set is a type. `DisplayKind`, `DisplayVariant`, `DisplaySurface`, `DisplayDeltaDirection`, `DisplayAlign`, `DisplayAction`, `DisplayChip`, `DisplayFact`, `DisplayFactGroup`, `DisplayStatItem`, `DisplayBreakdownLine`, `DisplayMeterPart`, `DisplayChartPoint`, `DisplayTableColumn`, `DisplayDiffItem`, `DisplayRecordItem`, `DisplayPersonItem`, `DisplayContactItem`, `DisplayListItem`, `DisplayTimelineItem`, `DisplayTimelineState` and `DisplayAccordionItem` are removed with it, and so is `KlyrooDisplayOptions.WarnOnUnknownVariant`, which had nothing left to warn about. Where each kind went:
  - Alert is `KlyAlert`, Chart is `KlyChart`, Table is `KlyTable`, Person is `KlyUser` (one person) and `KlyAvatarGroup` (the `group` variant), Timeline is `KlyTimeline`, Empty is `KlyEmpty`, Accordion is `KlyAccordion`, Media is `KlyImage` (and the gallery), Meter is `KlyMeter`, Stat is `KlyStat` and `KlyStatGroup` (the `row` variant), Facts is `KlyFacts`, Breakdown is `KlyBreakdown`, Diff is `KlyDiff`, Record is `KlyRecordList`, Date is `KlyDateTile`, Text is `KlyText`, and Heading is the page and section headings of Klyroo.UI.
  - List is `KlyList`, except the `files` variant, which is `KlyFileList` here, typed on the new `FileListItem` instead of `DisplayListItem`: it wraps a `FilePreviewFile` (`Href` and `FileName` become `Src` and `Name`, `FileSize` becomes `Size`, `MimeType` becomes `Mime`) and keeps `Description`, `Meta`, `Icon` and `Tone`, with `Tone` a `KlyColor?` coloring the badge and `Icon` replacing the extension in it. A `FilePreviewFile` converts to an item implicitly, and every item is part of the gallery a click opens.
  - Code is `KlyCodeBlock` here: `Value` becomes `Code`, `Title` becomes `Label`, and `Language` is a `CodeLanguage?` instead of a string. The `secret` variant is its own component, `KlySecretBlock` (`Value`, `Label`, `VisibleChars`, `Copy`).
- **Breaking:** `CodeHighlighter` takes and returns a `CodeLanguage` enum (`Bash`, `CSharp`, `Css`, `Html`, `JavaScript`, `Json`, `Less`, `Python`, `Scss`, `Sql`, `TypeScript`, `Xml`, `Yaml`) where it used string names. `Tokenize` and `CanHighlight` take a `CodeLanguage?` (`null` is plain text), `Languages` is an `IReadOnlyList<CodeLanguage>`, and `ResolveLanguage` and `ResolveFileName` return a `CodeLanguage?`: they stay the way to turn a name, an alias, an extension or a file name that comes from outside the program into the typed value. `CodeHighlighter.Name(language)` gives the canonical lowercase name.
- **Breaking:** the closed sets of text values of the players are enums. The markup is unchanged (the `preload` and `kind` attributes): `KlyVideoPlayer.Preload` and `KlyAudioPlayer.Preload` are a `MediaPreload` (`None`, `Metadata`, `Auto`) and `VideoPlayerTrack.Kind` is a `VideoTrackKind` (`Subtitles`, `Captions`, `Descriptions`, `Chapters`, `Metadata`). Still text, on purpose: `AspectRatio` (a CSS value), `Icon` (an Iconify name) and the labels.
- **Breaking:** `DisplayTexts` loses the texts of the removed blocks (`ReadMore`, `ShowLess`, `ShowDetails`, `HideDetails`, `CopyValue`, `NoData`, `ChartValue`, `Meter`, `Today`, `Tomorrow`, `InDays`, `DaysOverdue`, `DayCount`, `AllDay`, `Unscheduled`, `Duration`, `ImageAlt`, `MediaAlt`, `NothingToShow`), in every locale. They are texts of Klyroo.UI components now. `ShowMore`, `Details`, `CopyCode`, `Secret`, `Code`, `Reveal` and `Conceal` stay.
- `klyroo-display.css` is rebuilt for the remaining components and is about a quarter smaller.
- `docs/concepts.md` now says that the clip rules of the players (`MaxPlays`, `Seekable`, `Start`, `End`) are enforced in the browser only, that the file stays downloadable, and how to count plays on the server with `PlaysChanged`.

### Fixed

- The English notice of a converted preview says "an Office file" and "an Image file" instead of "a Office file" (`DisplayTexts.ConvertedPreview`, Blazor and MAUI).
- The header of the file preview (`KlyFilePreviewProvider`) was a `<header>`. Outside sectioning content that is a banner landmark, so an open preview gave the page a second banner (axe: `landmark-no-duplicate-banner`, `landmark-unique`). It is a `div`; `data-slot="file-preview-header"` and its classes are unchanged.
- The CSV preview draws at most the first 50 columns, with a notice (`DisplayTexts.CsvColumnsTruncated`, in the 12 locales), as it already kept the first 1,000 rows: a file of thousands of columns drew millions of cells.
- A file of `KlyFileList` whose address `SafeUrl` refuses is no longer an `<a>` without `href`, which the keyboard could not reach: its name is a button when the preview can open it, and plain text otherwise.
- The CSS, SCSS and Less highlighter reads ahead at most once per character: a statement that ends inside the look-ahead of the previous one (a `;` within parentheses, as in a Less mixin) reuses its answer, where it read the next 1000 characters again (about 20 million reads for 40 000 characters of `(;`). The timing test of the pathological inputs measures processor time and runs alone, so a loaded machine no longer fails it.
- Disposing `KlyAudioPlayer` or `KlyVideoPlayer` no longer throws when the `detach` call of the media module fails or times out (a `JSException` or `TaskCanceledException`): only a disconnected circuit was expected, and the exception surfaced from the disposal of the component.
- `KlySecretBlock` masks a new `Value` again: a block that was revealed and then received another secret (a list without `@key`, a dialog that shows several keys one after the other) showed the new secret in clear.
- The size and the date in the header of `KlyFilePreviewProvider` follow the culture of the page, as in `KlyFileList`: they were always invariant (`2.5 KB` and `2026-12-21` for a French user, where the list showed `2,5 KB` and `21/12/2026`).
- `FilePreviewService.FormatFileSize` picks the unit after rounding: a size just under 1 MB was `1024 KB` and one just under 10 KB `10.0 KB`; they are now `1.0 MB` and `10 KB`. Midpoints round away from zero (`10.5 KB` is `11 KB`, it was `10 KB`), and sizes from 1 TB are written in `TB` instead of thousands of `GB`.
- The CSV stage of `KlyFilePreviewProvider` parses the file once instead of on every render of the dialog (a zoom click, a gallery step, a parent update), like the text stage already kept its highlighting.
- Arrow keys, Home and End pressed on the seek or volume slider of a video or audio file in a `KlyFilePreviewProvider` gallery move the slider only: they also went to another file, since the keys reached the gallery navigation of the dialog. The keys pressed on a player stay with the player; Escape still closes the preview.
- A long file name in `KlyFileList` wraps instead of being cut.
- The control bar of `KlyVideoPlayer` and `KlyAudioPlayer` answers the width of the player itself (container queries): under 672 px (576 px for the audio player) the timeline takes its own full row above the buttons, the volume slider goes under 448 px, the speed and picture-in-picture buttons under 320 px and the time under 240 px. On a phone the bar no longer wraps over the video, the seek slider no longer runs into the play button or the duration, and the centre play button leaves the bar its room. The audio player is a rounded box instead of a pill (still a pill on one row).
- `KlyFileList` draws the extension when the `Icon` of an item is not an icon the app has (it drew an empty badge), and the generic file icon for a file with no extension and no type; the badges have one minimum width and an idle one a hairline ring, so the names line up and the badge shows on a dark page; the Show more button lines its label up with the rows.
- The emphasised lines of `KlyCodeBlock` (`HighlightLines`) are filled with a tint of the primary color, visible in light mode where the neutral fill was almost the color of the block.
- `KlyFilePreviewProvider` traps Tab and Shift+Tab inside its dialog and returns the focus to the element that had it before the overlay opened, the way `KlyModal` does. Before, Tab walked out into the page behind the overlay and closing left the focus on the page body.

- Klyroo.Display.Maui gets the fixes of the Blazor controls: `KlySecretBlock` masks a new `Value` again after a reveal; the download button and the actions of the preview and of the players refuse `javascript:`, `vbscript:` and non-media `data:` addresses; the CSV stage draws at most 50 columns, with a notice (`DisplayTexts.CsvColumnsTruncated`); file sizes use the new `DisplayTexts.FileSizeUnits`, and the line under the title and the type in the details name the kind with the new `DisplayTexts.FileKind` (`PDF`, `Office document`, `File` where it showed the enum name `Pdf`, `Office`, `Other`), with the separators and the short date of the current culture instead of the invariant ones. Media keys are not ported: the native players have no keyboard handling.

### Added

- `KlyFilePreviewProvider.SanitizeMarkdownHtml` and `KlyrooDisplayOptions.SanitizeMarkdownHtml` (`Func<string, string>`): opt-in, they clean the HTML of `MarkdownRenderer` before it is inserted as markup (the parameter wins over the options). The new `MarkdownHtmlSanitizer.Sanitize` in Klyroo.Display.Core is a built-in allow-list for Markdown output: it keeps the elements Markdown produces and links and images with a safe address, and drops scripts, frames, SVG, event handlers, `style`, `id` and `class` (except `language-*` on code), `javascript:` and `data:text/html` addresses and comments, escaping every text and value again. Recommended for any Markdown your users write; without it nothing changes. See the [Markdown section of the guides](docs/guides.md#preview-csv-markdown-and-text-that-you-already-hold).
- `DisplayTexts.FileSizeUnits` and `FilePreviewService.FormatFileSize(bytes, culture, units)`: file sizes are written with the units of the locale (`2,5 Ko` in French, `2,5 КБ` in Russian) in `KlyFileList` and in the header and details of `KlyFilePreviewProvider`. The details panel used the invariant culture for the size; it now uses the culture of the page, like the header.
- `DisplayTexts.FileKind`, the name of a file kind in the 12 locales (`"PDF"`, `"Image"`, `"Vidéo"`, `"Office document"`). The header of `KlyFilePreviewProvider` and the type row of its details show it, where they showed the name of the enum value (`Pdf`, `Csv`).
- `KlyCodeBlock`: code with syntax highlighting, a label, a copy button, `LineNumbers` and `HighlightLines`, a list of `CodeLineRange` (a single `int` converts, `new CodeLineRange(4, 5)` is a run, counted from 1) whose lines get a neutral fill and an accent marker in the gutter. The lines are one element each (`data-slot="code-line"`, `data-line`, `data-highlighted`) only when one of the two options is used, the line breaks stay inside their line, and the text content, the selection and the copy button still give the code as it is.
- `KlySecretBlock` and `KlyFileList`, see the breaking change above. The three components follow the slot model of Klyroo.UI: `KlyrooDisplayOptions.CodeBlock`, `SecretBlock` and `FileList` are themes you extend in `AddKlyrooDisplay`, and `CodeBlockUi`, `SecretBlockUi` and `FileListUi` override the slots of one instance through `Ui`, with the `token*` slots for the colors of the code. `KlyFileList` has `Max` and `Step`, a Show more button like the former list, and shows the size, the description and the meta text or date of each file.
- `CodeHighlighter.Highlight(code, language)` returns the code as escaped markup with `data-token` spans and no style, for pages Blazor does not render (an e-mail, a static page, a PDF), and `CodeHighlighter.TokenName`, `CodeLanguage` and `CodeLineRange` are public in `Klyroo.Display.Core`.
- A documentation site at https://klyroo.github.io/klyroo-display/, built from `README.md` and `docs/` and published by `.github/workflows/docs.yml` (the build is `docs-site/` of klyroo-stack). `docs/site.yml` sets the title, tagline, install command, NuGet packages, order of the pages and accent color; the Markdown files themselves are read as they are.
- The seek slider of `KlyAudioPlayer` and `KlyVideoPlayer`, and the progress bar of a non-seekable player, have an `aria-valuetext` such as "0:37 of 1:00", so a screen reader announces the position in the clip instead of a bare number. The text is `DisplayTexts.SeekValueText`, translated in all twelve locales.
- Syntax highlighting. `CodeHighlighter` in `Klyroo.Display.Core` (`Tokenize`, `ResolveLanguage`, `ResolveFileName`, `CanHighlight`, with `CodeToken` and `CodeTokenKind`) is a hand-written scanner without dependencies or regular expressions, safe for trimming and NativeAOT, for C#, JavaScript, TypeScript, JSON, HTML (Razor expressions, `script` and `style`), XML, CSS, SCSS, Less, SQL, Python, Bash and YAML. It never throws, its tokens concatenate to the input, and it leaves a code over 100,000 characters or 5,000 lines, or with no language, as plain text. `KlyCodeBlock` highlights its `Language` (`Highlight` turns it off), and `KlyFilePreviewProvider` highlights text files from their extension. Each colored token is a `span` with `data-token` and a class that uses a Klyroo.UI semantic text color.
- `DisplayTexts`, the built-in texts of every component (labels, counters, accessible names), with one set per locale of Klyroo.UI in `DisplayLocales` (English and French reviewed, the ten others drafts). A component shows the set of its current Klyroo.UI locale. `KlyrooDisplayOptions.Texts(localeCode, change)` changes the set of a locale, and a locale added to Klyroo.UI starts from the set of the language it resolves to.
- `KlyAudioPlayer` and `KlyVideoPlayer` have a volume slider that raises `VolumeChanged` (hidden with `MediaPlayerControl.Volume`, like the mute button), `SetVolumeAsync`, and a denser bar with `Compact`.
- `KlyVideoPlayer` has picture-in-picture and fullscreen buttons (`MediaPlayerControl.PictureInPicture` and `Fullscreen`), shown once the browser reports support, with `TogglePictureInPictureAsync` and `ToggleFullscreenAsync`. Picture-in-picture stays hidden when `Seekable` is `false`.

### Changed

- `AddKlyrooDisplay` takes an optional `Action<KlyrooDisplayOptions>`. Code compiled against the previous signature must be recompiled.
- The player keys (Space, K, M) are handled by the media module on the player root, and only when the root itself has the focus. The players no longer have a Blazor `onkeydown` handler.

### Fixed

- `Disabled` on the players now also disables the mute button and the volume slider, as its summary said.
- Space on a focused player button clicked it and also toggled playback, and M on the mute button muted twice.
- Turning captions off in `KlyVideoPlayer` was undone by the next render when a track was `Default`.
- `OnLimitReached` was not raised when a play was requested on a locked player, although its summary said so.
- With `Download` set and no `DownloadFileName`, the players rendered `download="True"`; the file name now comes from the URL, or the browser picks one for a `data:` or `blob:` URL.
- `KlyFilePreviewProvider` moves the focus into its dialog when it opens, so the keyboard shortcuts work at once, and a preview expanded to fullscreen no longer stays expanded for the next one.
- A `FilePreviewAction` with only `Href` rendered a button that did nothing; it renders a link.
- The text preview said "1 lines" for an empty file and never used the singular.

- `KlyAudioPlayer` and `KlyVideoPlayer` now play their media. A JavaScript module drives the `audio` or `video` element: the buttons play, pause, seek, mute and change the speed, the position and the duration come from the element, and playback stops at `End` and ends the play. `Autoplay` and `Volume` take effect, `OnTimeUpdate` is raised during playback, and the CC button of the video player switches the shown track.
- `KlyVideoPlayer` has `CompletePlayAsync`, like `KlyAudioPlayer`.
- Because the players now import `_content/Klyroo.Display/klyroo-display-media.js`, a bUnit test that renders one in strict JS interop mode needs `JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;`.

## [0.1.0-preview.2]

### Changed

- Dedicated 256x256 NuGet package icon (`#ec4899` Klyroo.Display pink accent) and `.NET 10` + `.NET 11` multi-targeting (`net10.0;net11.0`).

## [0.1.0-preview.1] - 2026-11-24

### Added

- `KlyDisplay`, one component that renders 19 kinds of read-only blocks (heading, text, alert, facts, stat, breakdown, meter, chart, table, diff, record, person, list, timeline, date, media, code, empty and accordion) from typed models, with variants, surfaces, a loading skeleton and a Show more reveal.
- A `secret` code block that masks all but the last characters of a value, with a Reveal toggle and a copy button.
- `FilePreviewService` and `KlyFilePreviewProvider`: a file preview overlay for PDF, images, video, audio, CSV, Markdown and text, in a modal, drawer or fullscreen container, with galleries, keyboard navigation, image zoom and rotation, a details panel, custom actions, downloads and renditions of files the browser cannot show.
- `Klyroo.Display.Core`, a UI-free package with file kind detection from MIME type and extension, a CSV and TSV parser with RFC 4180 quoting and delimiter detection, and file size formatting. It is NativeAOT compatible and trimmable.
- `KlyAudioPlayer` and `KlyVideoPlayer` control bars that model a clip window, a play quota, a non-seekable timeline, playback rates, captions and downloads, and report them through callbacks.
- Support for .NET 10, Interactive Server, WebAssembly, Auto and static server rendering, and declared support for the `browser`, `ios`, `android`, `maccatalyst` and `windows` platforms of .NET MAUI Blazor Hybrid.

[Unreleased]: https://github.com/klyroo/klyroo-display/compare/v0.1.0-preview.1...HEAD
[0.1.0-preview.1]: https://github.com/klyroo/klyroo-display/releases/tag/v0.1.0-preview.1
- The chart passes `TIndex="string"` to the typed `KlyChart<TItem, TIndex>` of Klyroo.UI, so Klyroo.Display needs the Klyroo.UI that has it.

### Fixed

- `KlyFilePreviewProvider` traps Tab and Shift+Tab inside its dialog and returns the focus to the element that had it before the overlay opened, the way `KlyModal` does. Before, Tab walked out into the page behind the overlay and closing left the focus on the page body.

### Added

- A warning in the log (`ILogger<KlyDisplay>`) when `Variant` is not a variant of the `Kind`, which renders the default layout (a typo such as `"linee"` used to fail silently). It is on in Development (`ASPNETCORE_ENVIRONMENT`), logged once per component and variant, and `KlyrooDisplayOptions.WarnOnUnknownVariant` turns it on or off, for WebAssembly and MAUI apps for example.
- The seek slider of `KlyAudioPlayer` and `KlyVideoPlayer`, and the progress bar of a non-seekable player, have an `aria-valuetext` such as "0:37 of 1:00", so a screen reader announces the position in the clip instead of a bare number. The text is `DisplayTexts.SeekValueText`, translated in all twelve locales.
- `KlyDisplay.ChartFormat` (`Func<double, string>`) formats the values of a Chart: funnel steps, axis ticks, tooltip and data table. Without it values use the format culture of the locale in effect, with thousands separators, instead of the raw number. `DisplayTexts.ChartValue` names the series of an untitled chart, in all twelve locales.
- The `schedule` variant of the Timeline block: an agenda grouped by day, sorted by `DisplayTimelineItem.Date`, with a time column (`09:00 – 10:30` in the culture of the locale, or the new "All day" text), the length of the event ("1 h 30 min"), the title, description, actor, icon and tone, `aria-current` on the current event and a muted done event. Events without a date come last under an "Unscheduled" heading. It works with `Max` and `Step`, and uses an `ol` per day under an `h4` with `time` elements and `datetime` attributes. `DisplayTimelineItem` has a new last parameter `EndDate`, and `DisplayTexts` has `AllDay`, `Unscheduled` and `Duration` in all twelve locales.
- Syntax highlighting. `CodeHighlighter` in `Klyroo.Display.Core` (`Tokenize`, `ResolveLanguage`, `ResolveFileName`, `CanHighlight`, with `CodeToken` and `CodeTokenKind`) is a hand-written scanner without dependencies or regular expressions, safe for trimming and NativeAOT, for C#, JavaScript, TypeScript, JSON, HTML (Razor expressions, `script` and `style`), XML, CSS, SCSS, Less, SQL, Python, Bash and YAML. It never throws, its tokens concatenate to the input, and it leaves a code over 100,000 characters or 5,000 lines, or with no language, as plain text. `KlyCodeBlock` highlights its `Language` (`Highlight` turns it off), and `KlyFilePreviewProvider` highlights text files from their extension. Each colored token is a `span` with `data-token` and a class that uses a Klyroo.UI semantic text color.
- `DisplayTexts`, the built-in texts of every component (labels, counters, accessible names), with one set per locale of Klyroo.UI in `DisplayLocales` (English and French reviewed, the ten others drafts). A component shows the set of its current Klyroo.UI locale. `KlyrooDisplayOptions.Texts(localeCode, change)` changes the set of a locale, and a locale added to Klyroo.UI starts from the set of the language it resolves to.
- `KlyAudioPlayer` and `KlyVideoPlayer` have a volume slider that raises `VolumeChanged` (hidden with `MediaPlayerControl.Volume`, like the mute button), `SetVolumeAsync`, and a denser bar with `Compact`.
- `KlyVideoPlayer` has picture-in-picture and fullscreen buttons (`MediaPlayerControl.PictureInPicture` and `Fullscreen`), shown once the browser reports support, with `TogglePictureInPictureAsync` and `ToggleFullscreenAsync`. Picture-in-picture stays hidden when `Seekable` is `false`.
- New `KlyDisplay` variants: `ring` for Meter, `line` for Chart, `sticky` for Table (a header that stays visible over rows scrolling in a box) and `log` for Timeline (a compact line per event, starting with its date and time).
- `KlyDisplay.HeadingLevel` chooses `h1` to `h6`, and `CompareColumns` with `DisplayBreakdownLine.CompareValue` gives a Breakdown a two-column comparison layout.
- Model members that were declared but not rendered now are: `Tone` on facts, stat items, breakdown lines, meter parts, chart points, records, people, list items and timeline events (as `data-color`, so theme and custom colors apply); `DisplayChip.Icon`; `DisplayFact.Hint`; `DisplayBreakdownLine.Detail` and `Chip`; `DisplayMeterPart.ValueLabel`, `Icon` and `Max` (with a legend); `DisplayDiffItem.Note`; `DisplayRecordItem.MetaIcon`, `ImageSrc`, `Badges`, `TrailingCaption` and `OnClick`; `DisplayPersonItem.AvatarSrc`; `DisplayContactItem.Icon` and `Href`; `DisplayListItem.Icon`; `DisplayTimelineItem.Date` and `Icon`; `DisplayAction.Target`; `FilePreviewAction.Icon` and `Href`; and `FilePreviewFile.Id`, which keys the gallery thumbnails.
- `MaxLines` clamps a Text block to that number of lines instead of always two.

### Changed

- `KlyDisplay.Language` now selects the syntax highlighting, as well as labelling a Code block. A Code block with a supported `Language` renders colored `span` elements inside `code`; set `Highlight="false"` to keep the previous plain output.
- `AddKlyrooDisplay` takes an optional `Action<KlyrooDisplayOptions>`. Code compiled against the previous signature must be recompiled.
- The player keys (Space, K, M) are handled by the media module on the player root, and only when the root itself has the focus. The players no longer have a Blazor `onkeydown` handler.
- The countdown text for a past date says "1 day overdue" in the singular, and the range length says "1 day".

### Fixed

- `Disabled` on the players now also disables the mute button and the volume slider, as its summary said.
- Space on a focused player button clicked it and also toggled playback, and M on the mute button muted twice.
- Turning captions off in `KlyVideoPlayer` was undone by the next render when a track was `Default`.
- `OnLimitReached` was not raised when a play was requested on a locked player, although its summary said so.
- With `Download` set and no `DownloadFileName`, the players rendered `download="True"`; the file name now comes from the URL, or the browser picks one for a `data:` or `blob:` URL.
- `KlyFilePreviewProvider` moves the focus into its dialog when it opens, so the keyboard shortcuts work at once, and a preview expanded to fullscreen no longer stays expanded for the next one.
- A `FilePreviewAction` with only `Href` rendered a button that did nothing; it renders a link.
- The text preview said "1 lines" for an empty file and never used the singular.
- The `row` Stat dropped `Title`, an Alert with an empty `Value` hid its `Description`, and countdown and range dates ignored `Title`.
- The `group` Person ignored each person's `Description` and `Chip`; they now appear in the avatar tooltip.
- A Stat with an unknown variant used the plain surface instead of the documented muted one.
- A Person block without `People` or `Title` showed the name "User"; it now shows no name and a person icon.

- `KlyAudioPlayer` and `KlyVideoPlayer` now play their media. A JavaScript module drives the `audio` or `video` element: the buttons play, pause, seek, mute and change the speed, the position and the duration come from the element, and playback stops at `End` and ends the play. `Autoplay` and `Volume` take effect, `OnTimeUpdate` is raised during playback, and the CC button of the video player switches the shown track.
- `KlyVideoPlayer` has `CompletePlayAsync`, like `KlyAudioPlayer`.
- Because the players now import `_content/Klyroo.Display/klyroo-display-media.js`, a bUnit test that renders one in strict JS interop mode needs `JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;`.
- Clicking a file in the `files` variant of a List opened the wrong file when an earlier item had no `Href`.

## [0.1.0-preview.1] - 2026-11-24

### Added

- `KlyDisplay`, one component that renders 19 kinds of read-only blocks (heading, text, alert, facts, stat, breakdown, meter, chart, table, diff, record, person, list, timeline, date, media, code, empty and accordion) from typed models, with variants, surfaces, a loading skeleton and a Show more reveal.
- A `secret` code block that masks all but the last characters of a value, with a Reveal toggle and a copy button.
- `FilePreviewService` and `KlyFilePreviewProvider`: a file preview overlay for PDF, images, video, audio, CSV, Markdown and text, in a modal, drawer or fullscreen container, with galleries, keyboard navigation, image zoom and rotation, a details panel, custom actions, downloads and renditions of files the browser cannot show.
- `Klyroo.Display.Core`, a UI-free package with file kind detection from MIME type and extension, a CSV and TSV parser with RFC 4180 quoting and delimiter detection, and file size formatting. It is NativeAOT compatible and trimmable.
- `KlyAudioPlayer` and `KlyVideoPlayer` control bars that model a clip window, a play quota, a non-seekable timeline, playback rates, captions and downloads, and report them through callbacks.
- Support for .NET 10, Interactive Server, WebAssembly, Auto and static server rendering, and declared support for the `browser`, `ios`, `android`, `maccatalyst` and `windows` platforms of .NET MAUI Blazor Hybrid.

[Unreleased]: https://github.com/klyroo/klyroo-display/compare/v0.1.0-preview.1...HEAD
[0.1.0-preview.1]: https://github.com/klyroo/klyroo-display/releases/tag/v0.1.0-preview.1
