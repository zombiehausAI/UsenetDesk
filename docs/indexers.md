# Indexers

UsenetDesk searches Newznab indexers (address plus API key). Any number can be added; they are searched at the same time and the results merged.

## What is supported

- `t=caps` to learn what an indexer offers, `t=search`, `t=tvsearch` (season, episode, TVDB/IMDB id) and `t=movie` (IMDB id).
- Categories, a result limit, and a minimum pause between requests per indexer so a limited plan is not used up.
- The NZB is fetched only when you choose to get a release, never during a search.

## Duplicates

The same release often appears on several indexers. Results with the same title (ignoring case and punctuation), size, poster and posting day are merged, keeping the indexer with the lowest priority number. Matching on segment IDs needs the NZB, so that check happens in the download queue.

## Safety

- The API key is stored encrypted (context `indexer:{id}:apikey`) and is never returned by the API, shown in a list, logged, or put in an error message.
- Because the key travels in the address, plain `http://` is refused except for this computer. Redirects are not followed, so a key cannot be forwarded to another site.
- Replies are size-limited and parsed with DTD processing off.
- One failing indexer never hides the others' results; its reason is reported next to its name.

## Local API

`GET/POST /api/indexers`, `PUT/DELETE /api/indexers/{id}`, `POST /api/indexers/test`, `POST /api/indexers/{id}/test`, `POST /api/releases/search`. An update without `ApiKey` keeps the saved key; an empty one removes it.
