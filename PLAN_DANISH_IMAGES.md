# Danish dictionary images from Wikimedia Commons

**Status** — Implement step 1 in the normal Danish lookup flow. Stop for the user to try it in CopyWords and decide whether to continue. Steps 2–7 are optional and require explicit approval before starting step 2.

**Agent handoff** — Assign one step at a time after the preceding change is reviewed and available in the workspace. Read both repos’ `AGENTS.md` files and inspect the preceding change. Implement only the assigned step. Summarize what changed, how you verified it, and which interfaces the next step depends on. Stop for review.

The goal is to illustrate individual Danish dictionary meanings in CopyWords. **Leave the image blank whenever the match is uncertain.** For example, a treasure chest can illustrate _skat_ meaning treasure. The tax meaning must stay blank if that chest is the only candidate. Search Wikimedia directly using the Danish definition and examples.

## 1. Generate English image search phrases during Danish lookups

**Translations and CopyWordsDA** — Use the existing [client lookup](source/CopyWords.Core/Services/TranslationsService.cs) and [v3 lookup controller](../Translations/source/TranslatorApp/Controllers/TranslationController.cs). Every Danish word lookup triggers phrase generation on the backend, including requests without `includeImages`. Leave Spanish lookups, suggestions, and the existing translation prompts unchanged.

- In [TranslationsService](../Translations/source/TranslatorApp/Services/TranslationsService.cs), run one separate LLM call per Danish article alongside translation. Use a dedicated, versioned prompt independent of the translation prompt. Send all meanings together with request-local IDs, headword, part of speech, Danish definitions, context, and relevant examples.
- Ask for one short English search phrase per ID describing what a learner should see, or JSON `null` when a single picture would be ambiguous or misleading. For _skat_, “open treasure chest filled with gold coins” fits treasure. Leave the tax meaning blank.
- Map results by ID regardless of order. Ignore unknown IDs and leave missing or duplicate results blank. Keep the model and prompt version available for future reports. On model errors, invalid output, or phrase timeout, return the translations with missing phrases. Respect caller cancellation. Follow the time budget in step 4 from the start.
- Add an optional nullable `ImageSearchPhrase` to each meaning in the [backend model](../Translations/source/TranslatorApp/Models/WordModel.cs) and [client model](source/Parsers/Models/WordModel.cs). Preserve it through translation mapping. Older responses without the field should still load. Leave `ImageUrl` blank for Danish in this step.
- In Debug builds, show the phrase beside its Danish meaning in [MeaningsView](source/CopyWords.MAUI/Views/MeaningsView.xaml) so the user can review real lookups. Hide blank phrases. Keep phrases out of clipboard and Anki content. Stop before Wikimedia retrieval or image selection.

Use mocked LLM responses for automated tests covering multiple meanings, reordered IDs, skips, failures, and non-Danish requests. Check the v3 JSON round trip across both repos. Document how to point the Debug client at the updated backend and verify a normal Danish lookup.

### Try step 1 on Mac Catalyst

1. From the Translations root, run `dotnet run --project source/TranslatorApp --launch-profile https` with the usual local settings and a trusted development certificate. Use the HTTPS URL printed at startup (the profile defaults to `https://localhost:7113`).
2. In your existing `source/CopyWords.MAUI/appsettings.Local.json`, set `TranslatorAppUrl` to that base URL. Check that `TranslatorAppRequestCode` matches the backend's `GlobalSettings.RequestSecretCode`. Keep the other local settings in place. The app embeds this file at build time.
3. From CopyWordsDA, run `dotnet build source/CopyWords.MAUI/CopyWords.MAUI.csproj -c Debug -f net11.0-maccatalyst -t:Run`. Select Danish and look up _skat_ in the ordinary search box. Check the API log for `POST /api/v3/Translation/LookUpWord`. Enable `enable-danish-image-phrases` for the backend in LaunchDarkly before looking up the word.
4. Look for an italic English phrase under the treasure sense. The tax sense should have no phrase or image. Try _cykel_ for a concrete noun. Compare the meanings with the response field `definition.contexts[].meanings[].imageSearchPhrase`. A missing or null value hides the label. Copy a meaning to verify that the phrase stays out of the card.

**Decision point** — Let the user try Danish words in the app and judge the phrases and blanks. Wait for explicit approval before starting Wikimedia search.

## 2. Find Wikimedia candidates

**Translations** — Add a search service that accepts a short, meaning-specific query. Resolve a matching Wikidata concept when possible, try its [representative image](https://www.wikidata.org/wiki/Property:P18), then look for [Commons files depicting the concept](https://commons.wikimedia.org/wiki/Commons:Structured_data/Get_involved/Finding_data).

The search service takes a search phrase, its language code, and a cancellation token. Use the English phrase from step 1. Skip search for blank phrases. If the concept is ambiguous or yields no eligible files, search Commons directly with the phrase. Leave the final choice to step 3. Return an empty list if no eligible candidates remain.

- Return up to three candidates in priority order, deduplicated by Commons page ID. Include the page ID, title, description, source page URL, thumbnail URL, license name and URL, and optional Wikidata concept ID. Use thumbnails compatible with the client and Anki export.
- Initially accept only files clearly marked public domain or CC0. Skip files with missing or ambiguous reuse information. Follow the [Commons reuse guidance](https://commons.wikimedia.org/wiki/Commons:Reusing_content_outside_Wikimedia).
- Bound request time and candidate count, reuse repeated lookups, and respect cancellation.

Test recorded responses for ambiguous concepts, missing images, unsupported formats, missing licenses, duplicates, and unavailable services. Keep live searches separate from routine tests.

## 3. Select an image or leave the meaning blank

**Translations** — Connect the phrase generator from step 1 to the search service from step 2. If every phrase is blank, skip search and visual selection. Have a vision-capable model review the candidate thumbnails and descriptions for that specific meaning.

- Ask whether a learner could identify the intended meaning from the picture. Reject unclear subjects, competing interpretations, and weak associations.
- Accept only a supplied candidate ID or an empty selection. Resolve the URL from the candidate in code. Treat invalid responses and failed lookups as blanks.
- Capture the search phrase, candidates, decision, model, and prompt versions for later review. Keep prompts versioned so a report can be replayed.

Use mocked search and model responses in automated tests. Verify that an empty selection or unknown ID leaves the image blank.

**Manual review checkpoint** — Run the matcher manually on Danish articles supplied through normal client lookups, including multiple meanings of _skat_. Review a table of definitions, phrases, and selected thumbnails or blanks before integrating image responses in step 4. Record added latency and model cost. If live access is unavailable, mark this review pending.

## 4. Return selected images in v3 translation

**Translations** — Add the optional boolean query parameter `includeImages` (default `false`) to the [v3 lookup controller](../Translations/source/TranslatorApp/Controllers/TranslationController.cs). Only run Wikimedia retrieval and visual selection for opted-in Danish requests. Reuse the phrases already generated in step 1, with no second phrase call. Return the selected URL in the existing per-meaning `ImageUrl` and optional review metadata alongside it. Keep the candidate list bounded and exclude image bytes.

- Preserve the association between each definition and its own selection through [translation mapping](../Translations/source/TranslatorApp/Services/TranslationsService.cs). Check the [client lookup](source/CopyWords.Core/Services/TranslationsService.cs) and [client model](source/Parsers/Models/WordModel.cs) against the response.
- Both client and server currently allow 30 seconds. Keep the parallel phrase call from step 1 and start retrieval as soon as phrases are available using the parsed Danish input. Cap image work at five seconds per request across all meanings. Once translation is ready, wait at most one additional second for images and never beyond 27 seconds from request start. Cancel unfinished image work and return completed matches with the translations. Propagate caller cancellation separately.
- Test older clients, requests without opt-in, Spanish lookups, multiple meanings, partial failures, and cancellation. Review [HTTP samples](../Translations/source/TranslatorApp/HttpTests) and add a Danish lookup example.

### Response example

For `POST /api/v3/Translation/LookUpWord?includeImages=true`, this excerpt shows two entries from one context’s `meanings` array. All candidate metadata, including the license and URLs, is synthetic for this example. The backend supplies the exact inputs used for matching so the client can export them in step 6.

```json
[
  {
    "original": "samling af kostbarheder",
    "imageSearchPhrase": "treasure chest with gold coins",
    "imageUrl": "https://example.org/treasure.jpg",
    "imageReview": {
      "searchPhrase": "treasure chest with gold coins",
      "conceptId": null,
      "candidates": [
        {
          "pageId": 12345,
          "title": "File:Treasure.jpg",
          "description": "Open treasure chest with gold coins",
          "sourceUrl": "https://example.org/wiki/File:Treasure.jpg",
          "thumbnailUrl": "https://example.org/treasure.jpg",
          "license": "CC0",
          "licenseUrl": "https://creativecommons.org/publicdomain/zero/1.0/"
        }
      ],
      "selectedPageId": 12345,
      "queryModel": "example-query-model",
      "queryPromptVersion": "1",
      "selectionModel": "example-vision-model",
      "selectionPromptVersion": "1",
      "examplesUsed": []
    }
  },
  {
    "original": "en del af indkomsten der betales til det offentlige",
    "imageSearchPhrase": null,
    "imageUrl": null,
    "imageReview": null
  }
]
```

Include the input headword, part of speech and definition from the enclosing definition and meaning when saving a report. Verify the response example against both repos’ serializers before handing off to step 5.

## 5. Display Danish pictures

**CopyWordsDA** — Append `includeImages=true` to the existing lookup URL only for Danish lookups and read the optional metadata. Use the existing [meaning image controls](source/CopyWords.MAUI/Views/MeaningsView.xaml). Keep the review metadata available to the meaning view model for step 6.

- Treat missing review metadata as unavailable for reporting. Test older responses, blank images, repeat lookups, and multiple meanings. Verify Spanish pictures, clipboard copying, and Anki media export.

## 6. Report and suppress wrong images

**CopyWordsDA** — Add **Wrong image** for Wikimedia results with optional reasons such as wrong meaning, unclear picture, or other.

- Save the report locally before hiding the image. Clear its selection so it cannot be copied or exported. If saving fails, show an error and allow retry.
- Suppress the rejected file for the same headword, part of speech, and definition across restarts. If the same rejected file returns, leave that meaning blank without a replacement request. Continue normal lookups and allow a different file for that meaning or the same file for other meanings. Handle repeated taps without duplicate reports.
  Expose `CreateSnapshotAsync(CancellationToken)` on the report store. Return a path to a private, complete JSON Lines copy or null when empty. Coordinate snapshot creation with writes and keep each snapshot stable while the share sheet uses it. Test rejection across restarts, duplicate taps, failed writes, and export during a write.

### Local report format

Store one UTF-8 JSON object per line in an app-private file. Include only reported matches. Each record should contain the following information.

| Group          | Fields                                                                                                                                               |
| -------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- |
| Report         | Schema version, UTC timestamp, app version, optional rejection reason                                                                                |
| Danish meaning | Headword, part of speech, definition, context, examples and translations used in the decision                                                        |
| Retrieval      | Search phrase, Wikidata concept ID if available, ordered candidates with IDs, titles, descriptions, source pages, thumbnail URLs and license details |
| Selection      | Selected file ID and URL, model identifiers and prompt versions for query generation and selection, any structured decision labels returned          |

Exclude credentials, request codes, device identifiers, unrelated lookup history, and image bytes. Preserve existing records if a write is interrupted. Use confirmed mistakes as regression cases and review a separate sample of displayed images and blanks to measure quality.

## 7. Share the review file from Settings

**CopyWordsDA** — Add **Settings → Image feedback → Share report file** to the [mobile](source/CopyWords.MAUI/Views/SettingsViewAndroid.xaml) and [desktop](source/CopyWords.MAUI/Views/SettingsViewWindows.xaml) layouts.

- Explain what the file contains. Show an empty state when there are no reports.
- Use the report store’s `CreateSnapshotAsync` from step 6 to share a snapshot named `copywords-image-reports.jsonl` through the system share sheet. The user can choose Dropbox when available, download the file on a Mac, and attach it to Codex for prompt review.
- Keep the local history and suppression rules after sharing or cancellation. Verify that a report added during sharing is present in the next export.

Test empty, single-record, and multiple-record files, including Danish characters and multiline examples. Open the exported file on a Mac and verify that a reviewer can trace a rejected image to its source and meaning.
