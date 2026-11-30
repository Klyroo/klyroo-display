# Components

3 pages, each with the live examples above their code, then the parameters, events and slots of its components. The same examples run in full, with their state, on [klyroo.xyz](https://klyroo.xyz/components); the [API reference](api-reference.md) lists every public type.

## All components

- [CodeBlock](components/code-block.md)\
  A block of source code with a label, syntax highlighting and a copy button (KlyCodeBlock), and a value that stays masked until the user reveals it (KlySecretBlock).
- [FileList](components/file-list.md)\
  A list of files, each with an extension badge, its name, its size and its date (KlyFileList), and the overlay that previews them (KlyFilePreviewProvider, driven through FilePreviewService).
- [MediaPlayers](components/media-players.md)\
  An audio control bar (KlyAudioPlayer) and a video frame with a control bar (KlyVideoPlayer) that can restrict playback to a clip, to a number of plays and to a timeline that cannot be moved.
