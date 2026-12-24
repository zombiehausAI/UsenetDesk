# Downloads

An NZB (from a search result or a file) becomes a job in the queue. Jobs run one at a time; each uses all the connections your servers allow for downloading.

## Pipeline

1. **Download.** Every article is fetched (any server that has it, lowest priority number first, block accounts last), yEnc-decoded and checked against its CRC. A part that arrives damaged is fetched once more, then left as a gap.
2. **Assemble.** When a file's last part is in, the file is joined at the right positions. The name comes from the yEnc header (most reliable), then the subject.
3. **Verify and repair.** If the release has PAR2 files, they check the result and repair gaps. Without PAR2, any missing part fails the job with a plain explanation.
4. **Unpack.** RAR, 7z and zip archives are unpacked with 7-Zip into a staging folder, then moved into place. Archives and PAR2 files are removed after a successful unpack.
5. **Place.** Finished files go to one folder per release under the downloads folder (`~/.usenetdesk/downloads` unless the `downloads.directory` setting says otherwise). Nothing is ever overwritten; clashes get "(2)".

## Pausing and restarting

Each decoded article is stored as its own small file until its file is assembled, so stopping at any moment (pause, quit, crash, power cut) loses at most the articles in flight. Resuming skips everything already stored. Unfinished work lives in `~/.usenetdesk/incomplete/<job>/`.

## Safety

- Names from Usenet are cleaned (paths, control characters, bidi tricks removed). Nothing can be written outside the release's folder.
- Before unpacking, the archive's file list is read and refused if it contains `..` or absolute paths, symbolic links, an absurd number of entries, more data than the disk can hold, or a bomb-like expansion ratio. After unpacking, any link is deleted and every file is set to mode 0600 (directories 0700), so nothing downloaded is executable.
- Downloaded files are never run or opened by UsenetDesk.
- `par2` and `7zz` run with argument lists (no shell) and a 2-hour limit. An archive password is passed to 7-Zip on its command line, so another user on the same machine could see it with `ps` while unpacking; it is stored encrypted at rest and never logged.
- NZB files are parsed with external entities and DTD fetching off, and are size-limited.

## Needs

`par2` and `7zz` (7-Zip). If one is missing the job says what to install; the release tarball bundles both.

## Local API

`GET/POST /api/downloads`, `POST /api/downloads/from-indexer`, `POST /api/downloads/{id}/pause`, `POST /api/downloads/{id}/resume`, `DELETE /api/downloads/{id}?deleteFiles=`. A `DownloadsChanged` event is pushed on every change.
