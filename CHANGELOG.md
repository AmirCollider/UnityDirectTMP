# Changelog

All notable changes to **Unity DirectTMP** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.2.1]

### Fixed
- **Compile errors (`CS0619`) on Unity 6.5+ where `Object.GetInstanceID()` is
  obsolete.** Unity 6.3 introduced `EntityId` and `Object.GetEntityId()` to
  replace 32-bit integer instance IDs, and Unity 6.5 turned
  `Object.GetInstanceID()` into a hard compile error:

  ```
  error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'
  ```

  Every cache keyed by object identity — `DirectFontSource`,
  `DirectFontLibrary`, `DirectFontBytes`, `DirectFontJoiner` and the Editor's
  `DirectFontInspector` — now uses `EntityId` / `Object.GetEntityId()` on
  Unity 6000.3 and newer, while keeping `int` / `Object.GetInstanceID()` on
  older releases back to Unity 2021.3. `DirectFontLibrary` also separates its
  imported-font cache from its file-path cache so `EntityId` keys are stored
  directly rather than converted to strings or truncated to `int`.

- **Deprecated `FindObjectsSortMode` overload in `DirectFontReport`.** Unity
  6.4 deprecated `FindObjectsByType` overloads that take a
  `FindObjectsSortMode` parameter as part of the same `EntityId` transition.
  `DirectFontReport` now calls
  `FindObjectsByType<DirectFont>(FindObjectsInactive.Include)` on Unity 6000.4
  and newer while keeping the older overloads for earlier releases.

### Unchanged
- Every public API, serialized field and `.meta` GUID is unchanged, and
  compatibility from Unity 2021.3 through Unity 6.5+ is preserved.

## [2.2.0]

### Fixed
- **A tag in the middle of a Persian sentence no longer turns the sentence
  around.** Text with tags in it was cut at every tag and each stretch between
  two tags was put in reading order on its own - and the stretches were then
  laid down in typed order, left to right. So `سلام <b>دنیا</b>` showed the
  bold word on the wrong side of the plain one, `<color=yellow>۱۰۰</color> سکه`
  printed its number at the end of the line instead of the start, a
  `<sprite>` stayed at the left edge of a right-to-left line, and a letter
  coloured on its own stopped joining the rest of its word. The README listed
  this as a limit. It was a bug, and it is gone: the letters are now shaped as
  one text and reordered as one paragraph, and every tag stays on the
  characters it was written around (see `DirectRichText` under Added).

- **Wrapped labels with tags drew the tags.** When a right-to-left label wraps,
  each display line is reordered on its own - and the tags inside a line were
  reordered with its letters, so `<b>` came out on screen as a literal `<b/>`
  and the bold landed on another word. That is every wrapping Persian label
  with any rich text in it, with "Fix wrapped lines" on, which is the default.

- **A wrapped line of a Persian paragraph that began with an English word was
  laid out left to right.** Each line took its direction from its own first
  letter, so a sentence that happened to wrap just before "TextMeshPro" put that
  one line in the wrong order while every other line read correctly. A line
  takes its paragraph's direction now, and the paragraph is resolved once, as
  UAX #9 asks: the full stop at the end of a line belongs to the sentence it
  ends, whatever the next line starts with.

- **Emoji were strong left-to-right letters.** Every character above U+FFFF is
  two UTF-16 halves, and both halves were classified "left to right" so that a
  reversal could not tear them apart. It also meant `😀 سلام` was laid out as an
  English paragraph (the emoji at the wrong end), and two emoji inside a Persian
  sentence came out in the opposite order to the one they were typed in. Emoji
  and the other pictographic blocks are neutral now, as Unicode says; Adlam,
  Hanifi Rohingya and the other right-to-left scripts above U+FFFF are right to
  left; mathematical digits are digits; and a pair a reversal turns around is put
  back the right way.

- **Brackets are resolved as pairs** (UAX #9 rule N0). The two halves of
  `(abc)` were each resolved from their own neighbours, and when those
  disagreed - a Latin word inside, Persian outside, a number after - the
  brackets ended up pointing different ways. Both halves now take the
  direction of what they enclose, the way every browser does it.

- **Windows line endings outside wrapped labels.** `DirectTMP.Prepare` split
  paragraphs at `\n` only, so the `\r` of every `\r\n` stayed on the end of a
  right-to-left line and was carried to its front. All three endings are
  paragraph boundaries now, and each is kept exactly as it was typed.

### Added
- **`DirectRichText.Prepare(text, shaper, direction)`**, **`Shape(text,
  shaper)`** and **`Reorder(text, direction)`** - the rich-text-aware versions
  of the three steps, which `DirectTMP` and `DirectDisplayText` now use. A span
  tag (`<b>`, `<color>`, `<size>`, `<link>`, `<font>`, `<mark>`, `<u>`,
  `<noparse>` and the rest) is a style worn by the characters inside it; after
  reordering each character still wears exactly that, and the tags are written
  back around every run that shares a style, properly nested, opened and closed
  again where reordering split a span in two. A sprite, `<space>`, `<pos>` or an
  unknown tag is one neutral object that moves with its neighbours and is
  written back as it was typed. `<br>` and `<page>` end a paragraph, as a line
  break does. A tag left open stays open, and the closing tag that was typed is
  the one that is written.
- **`DirectShaper.Shape(text, sourceIndices)`** and
  **`DirectFontJoiner.Shape(text, sourceIndices)`**, which say where each
  shaped character came from - what keeps tags in place once a ZWNJ has gone
  and a lam-alef has become one character.

### Verified
- `DirectBidi` was compared with a reference UAX #9 implementation (the
  `unicode-bidi` crate) on 144,000 generated strings of Persian, Arabic and
  Hebrew letters, Latin, three kinds of digit, brackets, punctuation, marks,
  emoji, CJK Extension B and Adlam, in all three paragraph directions: every
  one now comes out in the same order.
- The rich-text engine was run on 200,000 generated strings with random tags,
  sprites and line breaks, with and without wrapped lines: the markup it writes
  is always properly nested, every object comes back exactly once, every
  visible character keeps the style it had, and the letters are always exactly
  what the same text with no tags in it produces.
- 23 new Editor tests (`DirectRichTextTests`), one for each of the sentences
  above.

### Unchanged
- Text with no tags in it is reordered exactly as before, and text with no
  right-to-left letter in it is still returned untouched without being looked
  at twice. `DirectRichText.Apply`, `DirectTMP.Reorder` and every other public
  signature are as they were; `DirectDisplayText.Prepare(string, int)`, which
  Unity DocSnap finds by name, keeps its contract and now keeps IMGUI's
  `<b>`/`<color>`/`<size>` on their words too.

## [2.1.15]

### Fixed
- **Persian in Unity DocSnap's windows works again with DirectTMP installed.**
  DocSnap draws its Editor windows with IMGUI, which joins nothing and reorders
  nothing, and it has always handed its Persian strings to this package to be
  prepared — finding it by name, through reflection, so that it builds with or
  without DirectTMP in the project. The name it looks for,
  `UnityDirectTMP.DirectDisplayText.Prepare(string, int)`, was not part of the
  2.1.x releases, so the lookup quietly found nothing and every Persian window
  stayed a row of separate letters running backwards, with the fix installed
  right beside it. The class is back (see Added), and DocSnap 1.0.6 also finds
  the two halves it is made of in older 2.x releases.

### Added
- **`DirectDisplayText` — Persian and Arabic for text that is not a
  TextMeshPro label.** `Prepare(text)` and `Prepare(text, direction)` return
  the text as it should be drawn by IMGUI, an Editor window, a tooltip or a
  log line: Arabic-script letters joined (as Unicode presentation forms, which
  the Editor's fonts and their operating-system fallbacks carry) and every
  paragraph in reading order. `RightToLeft` forces the paragraph direction —
  what a window whose language is Persian wants, because its lines often open
  with an English word. Line endings of every kind are kept where they were,
  rich-text tags are never touched, and text with nothing to join or reorder
  comes back as it was, so a caller can send every string it draws through it.
  Pure C#, no Unity types.

  The signature is a contract other packages depend on, and the file says so;
  `DirectDisplayTextTests` fails the build if it ever changes again.

## [2.1.14]

### Added
- **A font field for emoji.** No text font carries colour emoji, so a label that
  mixed them with words was always going to come up short a glyph however many
  language fonts were filled in. `Emoji` is used when the text is mostly emoji,
  and — the part that matters more — it is added as a fallback ahead of every
  other font, so emoji render *inside* a Persian or Japanese sentence.

- **Japanese, Chinese and Korean can now have separate fonts.** One CJK font
  usually sets all three, and the existing `日本語 / 中文 / 한국어` field still
  does exactly that. But "usually" is not "always": a Japanese face and a
  Simplified Chinese face draw the same ideograph with visibly different
  strokes, and plenty of Japanese fonts carry no hangul at all. The three new
  fields are a finer override — filled in, the language wins; empty, the group
  font is used; with neither, `Font`. Nothing changes for anyone happy with one
  CJK font.

  Telling the three apart is done by what is actually in the text rather than by
  guessing: kana is Japanese, hangul is Korean, and Han on its own is Chinese.
  Japanese always carries kana, so a Japanese sentence out-votes its own kanji
  and lands on Japanese.

- **Any other script, as a list you add to.** Hebrew, Thai, Devanagari,
  Armenian, Georgian, cuneiform — each is somebody's whole project and none of
  them was ever going to get a field of its own. A rule is a name, the Unicode
  ranges from the chart, and a font:

  ```
  Name    Cuneiform
  Ranges  12000-123FF, 12400-1247F
  Font    NotoSansCuneiform-Regular.ttf
  ```

  Ranges accept the forms people actually type — `12000-123FF`, `U+12000-U+123FF`,
  `0x12000-0x12FFF`, a single codepoint on its own, and the en dash that a
  copy-paste out of a Unicode PDF produces. A reversed range is swapped rather
  than dropped. One typo in a list of six costs that range and not the other
  five, and the Inspector says which rules are live, which are ignored and why —
  a rule that silently matches nothing is the worst of the three outcomes.

  Rules are consulted before the built-in table, so a rule can also override a
  script the package already knows. Ties go to the built-in.

- **A Cyrillic font field**, for symmetry with the others. It was already
  detected; there was just nowhere to put a font for it.

- **"Whole font" — a rule with no ranges at all.** Turn it on and the font is
  used for *every* character it actually has a glyph for, read from the font's
  own `cmap` table. No Unicode chart, no typing, and no second copy of a fact
  the font already contains.

  Ranges are still there and still work; the box is disabled rather than hidden
  while the toggle is on, so turning it back off gives you what you typed.

- **The Inspector reads what a font really covers**, and says so under each
  rule: how many codepoints, and which ranges. There is a **Copy to Ranges**
  button that fills the box with them.

  This exists because of a support question that could not be answered from the
  Inspector at all. A cuneiform rule with correct ranges, a font in the slot,
  a healthy green "in use: 3 ranges, 1,216 codepoints" — and nothing on screen
  but empty boxes. The ranges were right. The **font** was the problem: a 2012
  Fontographer file with the cuneiform drawn onto ASCII slots, covering
  `0020-007E` and carrying no glyph anywhere near `U+12000`. Every surface in
  Unity — the font preview, the importer, the rule's own status line — looked
  correct.

  That shape of font is common for unusual scripts, and nothing in a range list
  can detect it. When a font has no glyph in any range its rule asks for, the
  Inspector now leads with that, shows the ranges the font *does* have, and
  says what to do about it.

  `DirectFontCoverage` parses formats 4, 12, 6 and 0, merges the subtables, and
  returns "covers nothing" for anything it cannot read — a truncated download,
  a CFF `.otf`, a file that is not a font. It never throws: this parses
  something somebody dropped into a field.

### Fixed
- **Emoji, and every other astral character, were invisible to script
  detection.** `DirectScripts` classified a `char`, and a `char` is a UTF-16
  code *unit*. Every emoji worth the name lives above U+FFFF, so 😀 arrived as
  two lone surrogates, neither of which is a letter — both scored "no script".
  A label of pure emoji therefore reported having no writing system at all, and
  the Inspector's "Writing systems" line said so.

  Nothing crashed and nothing was logged, which is why it survived thirteen
  releases. It is also why an emoji font field could not have been built on top
  of the old code: there was nothing there for it to win.

  Detection now walks codepoints rather than code units, so emoji, cuneiform,
  the CJK extension blocks beyond the BMP and every other astral script are
  counted. The walk is still allocation-free — it runs on every text change of
  every label, and the version it replaced allocated nothing.

  Variation selectors (U+FE0F), zero-width joiners (U+200D) and the keycap
  digits deliberately do **not** count as emoji: they are how emoji sequences
  are built, they are invisible on their own, and counting them would let a
  phone number pick the emoji font.

### Unchanged
- `DirectScripts.DominantOf` and `DirectFont.Script` still return the broad
  group — `Cjk`, not `Japanese` — so anything written against 2.1.13 keeps
  meaning what it meant. The specific answer is a new method,
  `DominantSpecificOf`, and new enum values with values of their own.
- Every new field is optional. A component with only `Font` set behaves exactly
  as it did before any of this existed.

## [2.1.13]

### Fixed
- **The first word of a wrapped Persian line dropped to the line below it, on
  its own.** 2.1.12 fixed the half of this that was a stale measurement. This is
  the other half, and it was never about measuring at all — the measurement was
  right and the line was then made one space wider than the answer it had just
  been given.

  ```
  اومدی! برای ورود با یک          خوش اومدی! برای ورود با یک
  خوش                    ← was    اکانت دیگه، دوباره همین رو    ← is
  اکانت دیگه، دوباره همین رو       بزن.
  بزن.
  ```

  TextMeshPro breaks a line **after** the space, so the space belongs to the
  line it broke — and when TextMeshPro decided that line fits, **it did not
  count that space.** Whitespace hanging off the end of a line is free.

  Reordering then moves it. UAX #9 rule L1 gives whitespace at the end of a line
  the paragraph's own direction, so in a right-to-left line it goes to the
  visual left — which, in a string that is now in *visual* order, is character
  zero. Still the end of the line to a reader. The **start** of the line to
  TextMeshPro. And a leading space is not free.

  So every line came back one space wider than the width it had just been
  measured and approved at. A line TextMeshPro has just broken is as full as a
  line can be, so the fullest ones went over by that one space and were wrapped
  a second time, shedding their last character run onto a line of their own. In
  visual order the last run is the *first* word of the sentence — which is why
  it was always the opening word of a line that fell through the floor, and why
  every line was still internally correct while the paragraph read as shuffled.

  The space that caused a break is now dropped from the line it broke. It is
  invisible at the end of a line, TextMeshPro was already drawing the line as
  though it were not there, and the line is now exactly as wide as the width it
  was measured at. Only whitespace at a break this package made is dropped: the
  end of a paragraph is the author's, and whatever they put there stays. A
  no-break space is never dropped — stopping exactly this is what it is for.

## [2.1.12]

### Fixed
- **A Persian sentence set from code came out with its lines shuffled, while the
  same sentence typed into the Inspector was fine.**

  > خوش اومدی! برای ورود با یک اکانت دیگه، دوباره همین رو بزن.

  drawn as `اومدی! برای ورود با یک` / `خوش` / `اکانت دیگه، دوباره همین رو بزن.`
  — every line internally correct, the lines themselves in the wrong places.

  2.1.5 fixed this by breaking the paragraph into display lines *first* and
  reordering each line on its own, and that pass is right and is still here.
  What was wrong is **when it was allowed to ask the question, and how long it
  was allowed to keep the answer.**

  Those breaks are written into the string as real `\n`, and the answer was
  filed under the *text* and nothing else — worked out once, in the `LateUpdate`
  after the text changed, and then never again for as long as that text stood.
  So one bad measurement was permanent.

  And in a game, the measurement is taken at the worst possible moment. **Unity
  rebuilds UI layout after `LateUpdate`**, on `Canvas.willRenderCanvases`. A
  label whose width is decided during that same frame — a panel that just
  opened, a layout group that just ran, a screen that just rotated — is
  *measured* at the width it had a moment ago and *drawn* at the width it has
  now. A font asset built moments earlier makes it worse: its atlas is a frame
  from being ready, so the measurement can report one line where two get drawn,
  and one line means the whole paragraph is reordered as a single unit — which
  is the shuffle, exactly.

  In the Editor none of that is true. The layout settled thousands of frames
  before anybody typed and the font has been warm since the scene opened, so
  the measurement is always right there. That is the whole of "it only happens
  in the game, and only for the strings that come from code".

  The breaks are now kept together with the question they were the answer to —
  the width, the font size, the character and word spacing, the margins, the
  style, the font asset — and worked out again the moment any of those moves.
  A wrong first measurement is corrected on the next frame instead of standing
  for the life of the scene.

- **Shrinking the font left a two-line sentence on two lines.** Same cause, seen
  from the other side. The break in the middle of the sentence is a real
  newline, and a real newline does not care that the text now fits on one line.
  Retyping the sentence was the only thing that fixed it, because retyping it
  was the only thing that asked the question again. Changing the size now asks
  it again, and so does changing the label's width, its spacing, its margins,
  its style or its font.

- **A measurement can be wrong without anything moving at all** — a font asset
  whose atlas was not ready yet gives back glyph widths that are not the ones
  that will be drawn. So what was actually drawn is now checked against what was
  asked for: more lines on the screen than were cut by hand means the
  measurement was not describing this label, and the work is done again. The
  check only ever runs in that direction — *fewer* lines on screen is an
  overflow mode dropping them, which is not this package's business — and it is
  bounded, so a `<br>` in the text costs a handful of frames rather than a
  re-measure every frame forever.

### Changed
- **A label with no right-to-left text in it no longer measures at all.**
  Working out where the display lines fall means asking TextMeshPro to generate
  the text, and a paragraph with nothing right-to-left in it cannot come out in
  the wrong order however it wraps. English, CJK and symbol labels now skip the
  pass outright — which matters more than it did, because the pass is no longer
  a once-per-text cost.
- Text set and drawn inside the same frame — `label.text = …` followed by
  `ForceMeshUpdate()` on the next line — is still reordered a paragraph at a
  time for that one frame, because finding the display lines means asking
  TextMeshPro to generate the text and we are being called from inside
  TextMeshPro generating the text. The next `LateUpdate` does the per-line pass
  properly and regenerates. `DirectFont.Rebuild()` forces it immediately for
  code that cannot wait a frame.

## [2.1.11]

### Fixed
- **An outline did nothing at all, on any label.** 2.1.0 answered "an outline on
  one label is an outline on every label using that font" with `Own material`,
  which gives the label a material of its own. That part was right and is still
  here. What it left out is where the outline itself was supposed to *live*.

  A material is the only place TextMeshPro keeps an outline, and the material
  behind a font asset this package generates is generated with it: built at
  load, with no file underneath. **Nothing set on it can be saved** — not by the
  scene, not by anything. So an outline set by hand held until the next reload,
  and a reload is a recompile, entering play mode, or reopening the scene.
  Every way of checking whether it worked went through one of those three, so
  from a chair in front of Unity the outline had simply never been applied.

  Worse, `Own material` made it *harder* to see: the label was moved onto an
  instance material, so an outline set on the shared material — the one thing
  in the project with an Inspector — was set on a material the label was no
  longer using.

  The outline is now a field on the component: **Outline ▸ Width** and
  **Outline ▸ Colour**. The scene saves it, it is written onto the label's own
  material every time that material is rebuilt, and it goes into the build. It
  belongs to one label, and asking for one gives the label a material of its own
  whatever the `Own material` checkbox says — an outline cannot be shared.

  Two smaller things were part of "it does nothing" and are fixed with it:

  - Widening an outline without widening the quad the letter is drawn on cuts
    the outline off at the edge of the glyph. `UpdateMeshPadding` is called, the
    way TextMeshPro's own material editor calls it.
  - The mobile SDF shader — the one a generated font asset is given — compiles
    its outline out entirely unless `OUTLINE_ON` is set, so writing the width
    alone changed nothing. The keyword is set with the width.

- **A label reported itself, in red, as a font that could not be built.**

  > Could not build a font asset from 'IranianSans'. If TextMeshPro's Essential
  > Resources are not imported yet, do that first…

  Nothing was wrong with the font. `OnValidate` threw away the font asset the
  component was holding, and `OnValidate` runs on every edit and on every
  deserialization — while the Inspector paints in between it and the next
  `LateUpdate`, which is where the asset was rebuilt. The Inspector was reading
  an answer that had been deleted a moment before the question, and blaming the
  project for it.

  `OnValidate` now asks for the work to be done again instead of forgetting what
  it knows, a build that fails leaves the previous asset in place rather than
  the label with nothing, and the Inspector builds the asset before it accuses
  anybody of anything.

- **`Could not build a font asset from '…'` in the Console, on every edit, for a
  font that was working.** `TMP_FontAsset.CreateFontAsset` refusing an imported
  `Font` is the *ordinary* way into the rescue that reads the `.ttf` itself, and
  2.1.8's rescue worked — but it never cached its result against the font, so
  every rebuild asked TextMeshPro again, was refused again, and wrote the same
  warning again. The rescued asset is now cached, the warning is not written for
  a font that is about to be built by other means, and a font that genuinely
  cannot be built is reported once instead of once per frame.

- **`Own material` could leave a label drawing out of the wrong atlas.** The
  instance came from TextMeshPro's `fontMaterial` getter, which caches the
  instance it made and — depending on the version — hands the same one back
  after the font asset underneath has been replaced. That instance still points
  at the previous atlas, so the label looks up this font's letters in the
  previous font's picture. A label that changes language changes font asset, so
  this was not a corner case.

  The material is copied here now, from the font asset's own, and checked
  against the atlas it was copied for on every frame it is used.

### Added
- **`Outline ▸ Width` and `Outline ▸ Colour`** on the Direct Font component, and
  `DirectFont.OutlineWidth` / `DirectFont.OutlineColor` to set them from code.
- **`DirectTMP.Outline(label, width, colour)`** — the same thing in one call.
- `DirectFont.Rebuild()`, which builds this label's font asset now rather than
  at the next frame and hands it back. The Inspector uses it so that dragging a
  slider shows its result immediately, rather than whenever the Editor next
  decides to tick a component in edit mode.
- A **Try again** button under the Inspector's error box, because a font that
  could not be built is no longer asked a second time — this is how you say "I
  have fixed the import settings now" without restarting anything.

### Changed
- The label's own material is copied from the font asset's rather than obtained
  from `TMP_Text.fontMaterial`, and is marked `DontSave` — so it can no longer
  be written into a scene file as an orphan pointing at an atlas that will not
  exist next time. The one it replaces is destroyed rather than left behind.
- Turning `Own material` off on a label with no outline now puts it back on the
  shared material, instead of leaving it on an instance it no longer needs.

## [2.1.10]

### Fixed
- **A label came out unjoined when its language was the one the game started
  in, and correct when you switched to that language.** Same label, same font,
  same text — the difference was only whether the text had ever changed.

  Rasterizing a glyph can fail for reasons that pass: the atlas has not been
  created yet, the face is not current, TextMeshPro is part-way through setting
  the asset up. `DirectFontJoiner` has always treated that as temporary and
  deliberately not remembered it, so that the next attempt could do better.

  There was no next attempt. A label shapes its text when the text **changes**,
  so a label whose first and only shaping pass landed in that window kept the
  unjoined result for as long as the scene lived. Switching language changes
  the text; starting in a language does not.

  The joiner now reports that it gave up on something recoverable, and
  `DirectFont` re-shapes while that is set — bounded to 30 frames, so a font
  that genuinely cannot supply a shape costs a handful of frames rather than
  every frame forever. In practice it settles on the second attempt.

### Added
- `DirectFontJoiner.RetryWanted` and `ClearRetryWanted()`, so the question
  "was that pass complete?" can be asked by anything driving shaping itself.

## [2.1.9]

### Fixed
- **The baked table always loaded as null**, so the bytes 2.1.7 carried into
  the build could not be read back out of it.

  `DirectFontBytesTable` was declared inside `DirectFontBytes.cs`. Unity finds
  a `ScriptableObject`'s `MonoScript` **by file name**, so it found nothing,
  and the generated asset was saved with no script attached:

  ```
  No script asset for DirectFontBytesTable. Check that the definition is in a
  file of the same name and that it compiles properly.
  Script attached to 'DirectTMPFontBytes' in asset
  'Assets/Resources/DirectTMPFontBytes.asset' is missing or no valid script is
  attached.
  ```

  Two console errors naming the problem exactly, and the package shipped past
  both of them. The class is now in `DirectFontBytesTable.cs`.

- The baker deletes a table that has no script attached before writing a new
  one, so a project carrying the broken 2.1.7 asset heals itself on the next
  bake rather than failing to create over it.

## [2.1.8]

### Fixed
- **A player build could end up with no font asset at all**, which is worse
  than the unjoined text 2.1.7 went after — and was hiding behind it.

  `TMP_FontAsset.CreateFontAsset(Font, …)` returns null whenever the importer
  kept the font's *name* instead of its outlines: "Include Font Data" off, or a
  Character mode that bakes a fixed bitmap. There has always been a rescue for
  that — read the `.ttf` off disk and build from the bytes — but the only route
  to the file was `AssetDatabase`, so **the rescue existed in the Editor and
  nowhere else**.

  In the Editor the font was rescued and the text was perfect. In a build
  `Load` returned null, `DirectFont.Apply` gave up before attaching its
  preprocessor, and the label was left on whatever font asset the scene
  happened to serialize — no shaping, no reordering, no font of ours. The
  symptom is the same shape as 2.1.7's, which is why one looked like the other.

  The rescue now falls through to the bytes baked in 2.1.7, so a build recovers
  exactly the way the Editor always has.

- `DirectFontReport` asked what the build was carrying *after* reporting the
  font asset, so the one case that most needed those lines — no font asset —
  was the one case that stopped before printing them. They come first now, and
  the no-asset path has a verdict of its own that distinguishes "the bytes are
  missing too" from "the bytes are here, the package is too old to use them".

## [2.1.7]

### Fixed
- **Persian and Arabic came apart in a player build while being perfect in the
  Editor.** This is the one that could not be seen from the place people look.

  The joiner takes each letter's joined shape from the font's own `GSUB`
  table, and reading `GSUB` needs the font's **bytes**. A font loaded from a
  path or from a `byte[]` carries its own; an imported Unity `Font` does not,
  and in the Editor that was covered by asking `AssetDatabase` where the
  `.ttf` was and reading the file. There is no `AssetDatabase` in a build and
  no `.ttf` beside it, so `DirectFontSource.BytesFor` returned `null`, the
  joiner reported "the font file could not be read", and every label fell back
  to the legacy presentation block — silently, on device only.

  The 2.1.0 notes said as much, in a Notes section, as though it were a
  limitation. It is not a limitation; it is the package not working where the
  game ships. A great many Persian faces fill that legacy block in badly or
  not at all — IranianSans, named in the 2.1.3 entry below, is one — so the
  text was right in the Game view and unjoined on the phone.

  The bytes are now **carried into the build**: every font a `DirectFont`
  points at is copied to a `.bytes` asset and listed in one table under
  `Resources`, automatically, before every build. Nothing is asked of the
  project and nothing else about it changes.

### Added
- **Bake Fonts For Build** on the menu, and the same bake as a build
  preprocessor so it can never be forgotten. It reads the fonts out of the
  scenes in Build Settings and out of every prefab, restores whatever scenes
  were open — unsaved ones included — and never fails a build: a bake that
  cannot run leaves exactly the 2.1.6 behaviour behind it.
- `DirectFontBytesTable`, at `Assets/Resources/DirectTMPFontBytes.asset`. It
  is regenerated by the bake but can also be edited, and a row added by hand
  survives being regenerated — so a font that nothing points at yet can still
  be made available on device.
- `DirectFontBytes.For(Font)` — the runtime lookup, for anything building font
  assets of its own.

- **A `link.xml`**, because carrying the bytes was only half of it. Registering
  a joined shape needs `TMP_FontAsset.TryAddGlyphInternal`, which is internal
  and reached by reflection — so nothing in the compiled code refers to it and
  managed stripping is free to remove it. When it goes, every Arabic shape
  falls back to the legacy presentation block again, in a player build only,
  with no error anywhere. `TMP_FontAsset` and the TextCore font engine are now
  preserved.
- `DirectFontJoiner.CanRasterizeByGlyphIndex`, so that question can be asked
  rather than guessed at.
- **`DirectFontReport`** — the diagnostic, on the device. Drop it on any
  GameObject and it draws, over the game and into the log, whether the font
  asset was built, whether the bytes were found, whether the glyph adder
  survived stripping, whether the joining rules were read, and where each
  shaped codepoint's glyph came from — `gsub`, `cmap` or nowhere. It ends with
  one line saying which of those is the problem.

  It is IMGUI on purpose: no canvas, no font asset and no setup, because those
  are the three things that might be what is broken.

### Notes
- `DirectFontSource.BytesFor` now falls through to the baked table for a font
  asset it did not build, so a `TMP_FontAsset` somebody else made joins on
  device too, not only in the Editor.
- The copies live under `Assets/Resources/DirectTMPFontData/`, named by the
  font's GUID. Two fonts called the same thing in two folders no longer
  collide, and a font whose name a file system will not take no longer has to
  be renamed.

## [2.1.6]

### Fixed
- **Windows line endings.** Unity's own text fields hand back `\r\n`, and the
  paragraph splitting was written for `\n` — so the `\r` stayed stuck to the
  end of the paragraph before it, where it did damage twice over: the
  reordering treated it as an ordinary character and carried it to the *front*
  of the right-to-left line, and TextMeshPro then drew it as a line break of
  its own. One invisible character, one stray blank line, and the first word of
  the paragraph adrift on a line by itself.

  All three endings — `\r\n`, `\r`, `\n` — are now recognised, and only `\n`
  is emitted.

- **The diagnostic was reporting the wrong thing.** `Diagnose Selected Label`
  printed `DirectTMP.Prepare`, which reorders a whole paragraph at a time —
  not what the component actually hands TextMeshPro, which is broken into
  display lines first. So a working per-line pass looked like it had never
  run, in a report meant to settle exactly that question. It now reports the
  component's real output, and the number of lines in it.

### Added
- `DirectTMP.Paragraphs(string)` — the splitting, pulled out as a pure method
  so it can be tested without a label, a font or a running Editor. **Twelve
  tests** cover it: every line ending, blank lines, leading and trailing
  breaks, and a check that no carriage return survives into a paragraph.

## [2.1.5]

### Fixed
- **The per-line reordering added in 2.1.4 was skipped for any text containing
  a line break the author typed** — so a message with a blank line in it fell
  straight back to the whole-paragraph reordering that 2.1.4 exists to replace,
  and came out with its lines in the wrong order exactly as before.

  The guard was `if the text has a newline, leave it alone`, written as though
  the author's breaks and TextMeshPro's wrapping were alternatives. They are
  not: a typed newline is a **paragraph boundary**, and each paragraph then
  wraps on its own. The text is now split on typed newlines first, and every
  paragraph gets measured and reordered a line at a time.

## [2.1.4]

### Fixed
- **A wrapped right-to-left paragraph came out with its lines in the wrong
  order** — the end of the sentence on the first line, the beginning on the
  last. Every line was internally correct, which is what made it so hard to
  look at.

  Reordering was being done once, for the whole paragraph. Reordering a
  right-to-left paragraph reverses it, so the last word of the sentence ends up
  at the start of the string — and TextMeshPro then wraps that string the way
  it wraps any string, first line first. So the first line on screen held the
  end of the sentence.

  Reordering now happens **per display line**, which is what the Unicode
  algorithm calls for: break the line first, reorder each line afterwards. The
  text is shaped but left in the order it was typed, TextMeshPro is asked where
  it would break *that* at this font, size and width, and the sentence is cut
  at those places and each piece reordered on its own. The measurement is
  honest rather than a guess — shaped text has the same glyphs as the text that
  will be drawn, so it breaks in the same places.

- Measuring restores the label's own text afterwards, and does not mark the
  scene modified for it.

### Added
- **Keep wrapped lines in order** on the component, on by default. Only there
  so it can be ruled out.

## [2.1.3]

### Fixed
- **One letter in a word could come out unattached while the rest were fine** —
  reported as ص: `کص` broke, `کصس` did not. Same letter, same font; the only
  difference is that the first needs ص's **final** shape and the second needs
  its **medial** one.

  Shapes were being taken from the font's legacy presentation block
  (`U+FE70..FEFF` / `U+FB50..FBFF`) whenever it had them, and only from the
  font's own OpenType joining rules when it did not. The legacy block is where
  a great many Persian fonts are careless: IranianSans carries a final sad at
  `U+FEBA` that is not drawn with a connecting stroke, while its medial sad is
  correct. So the one shape that block got wrong was the one shape that broke.

  The order is now reversed — **the font's own `GSUB` first, the legacy block
  only as a fallback for fonts with no joining rules at all.** GSUB is what the
  font uses when a real shaping engine sets it, so it is what the designer drew
  and tested. It is also one source of shapes per word instead of two: a word
  taking its kaf from Forms-A and its sad from Forms-B was taking two designs
  and hoping they met.

- A shape resolved from `GSUB` now **replaces** a character TextMeshPro had
  already added from the cmap, rather than being added alongside it.

### Added
- **Diagnose Selected Label** now reports, per shaped codepoint, whether its
  glyph came from the font's own joining rules (`gsub`) or from the legacy
  presentation block (`cmap`) — and says so plainly when any came from the
  latter, since that is nearly always the answer to "why is this one letter
  wrong".
- `joining rules read` in that report is now meaningful. It previously said
  `NO` whenever the font's GSUB had never been *asked for*, which was every
  font that had a presentation block — the opposite of informative.

## [2.1.2]

### Fixed
- **The component attached itself and then changed nothing.** This is the one
  that made text still come out wrong after everything else was right.

  TextMeshPro calls a text preprocessor from `ParseInputText`, and it only
  parses when `havePropertiesChanged` is set. The component was calling
  `SetVerticesDirty`, which rebuilds the **mesh** from text that has already
  been parsed. So a label whose text had been parsed before the preprocessor
  arrived — which is every label in an already-open scene — kept its unjoined,
  unreordered version and never asked again. Nothing about that looks like a
  missing re-parse from the outside: the component is there, the font is right,
  and the text is wrong.

- **Glyphs could be rasterized out of the wrong font.** The font engine keeps
  one face open at a time. Registering a joined shape asks for a glyph by
  INDEX, and an index means nothing without a face — so if another font's face
  happened to be current, that font's glyph number was rasterized into our
  atlas under our codepoint, and the label rendered the wrong letters. The
  face is now made current before every such request.

- Characters added to a font asset are now followed by
  `ReadFontAssetDefinition`, once per shaping pass, so they survive the lookup
  rebuild that anything touching the asset can trigger.

### Added
- **Unity DirectTMP ▸ Diagnose Selected Label.** One Console message per
  label: the text and its codepoints, the writing system, the font asset and
  its atlas mode, whether the preprocessor is attached, what the text shaped
  into, whether the font's joining rules could be read, and — the one that
  decides whether anything renders — exactly which shaped codepoints the font
  asset cannot draw.

## [2.1.1]

### Fixed
- **`'UnityDirectTMP.DirectFont' is missing the class attribute
  'ExtensionOfNativeClass'!`, once per label, on every scene load.**

  In 2.0.0 `Runtime/DirectFont.cs` was rewritten from the `Direct Font`
  *component* into a static font-loading helper — and kept its `.meta`, so it
  kept its GUID. Every `Direct Font` component in every existing scene still
  points at that GUID. Unity resolved it, found a static class where a
  `MonoBehaviour` had been, and said so once per instance, forever.

  `DirectFont` is a `MonoBehaviour` again, in that same file, under that same
  GUID — so the components in existing scenes bind to it instead of erroring.
  The loader moved to `Runtime/DirectFontLibrary.cs` with a GUID of its own.

  The component's font field carries `[FormerlySerializedAs("fontFile")]`, so a
  `Direct Font` left over from 1.x comes back **with its font still assigned**
  rather than empty.

- **The menu still did not appear.** 2.1.0 moved it to `Tools/`, which is a
  submenu, not the menu bar. It is now top-level: **Unity DirectTMP**, where
  1.x had it. The menu items also moved out of the Inspector file into
  `Editor/DirectTMPMenu.cs` — a menu declared inside a `CustomEditor`
  disappears if anything else in that file stops compiling, which looks
  exactly like a package that was never installed.

### Added
- **Unity DirectTMP ▸ Add Direct Font to Selection** now walks children, so
  selecting a Canvas does every label under it.
- **Unity DirectTMP ▸ Remove Direct Font from Selection**, so trying this
  package is not a one-way door.
- The package validator now fails if a file that a scene can bind to stops
  holding a `MonoBehaviour` of the same name — the exact mistake above.

### Changed
- `DirectTMPFont` is now `DirectFont`; the static loader is
  `DirectFontLibrary`. `DirectTMP`'s own API is unchanged.

## [2.1.0]

2.0.0 fixed the shaping but replaced the per-label component with one
project-wide setting. That was the wrong shape for anybody who uses more than
one font, so the component is back — with the three things it was missing.

### Added
- **`Direct Font` component.** Put it on a TextMeshPro label, give it a `.ttf`,
  done. One component, one label, one font; two labels with two fonts do not
  know about each other. Add Component ▸ **Unity DirectTMP ▸ Direct Font**, or
  **Tools ▸ Unity DirectTMP ▸ Add Direct Font to Selection**.

- **A font per language, on the same label.** Optional `Persian / Arabic`,
  `日本語 / 中文 / 한국어` and `English / Latin` fields. The script the text is
  actually in is worked out each time the text changes — by counting
  characters, so `"Unity ۱۲۳ سلام دنیا"` is Persian, not English — and the
  matching font is used. Fonts left empty fall back to `Font`. Whatever is
  assigned also goes into the chosen font's fallback list, so a Persian line
  with an English word in it still finds the English glyphs.

- **`Own material`.** Every TextMeshPro label using the same font asset shares
  **one** material, so an outline, dilate or glow set on one label is set on
  every label using that font. That is what shared materials are, not a bug in
  anything — but it surprises everybody. This gives the label a material of its
  own, through TextMeshPro's own `fontMaterial` instancing. On by default; turn
  it off on labels that share a look to get the batching back.

### Fixed
- **The menu did not appear.** It was registered under `Window/`, not on the
  top bar. It is now **Tools ▸ Unity DirectTMP**.

### Removed
- The project-wide font setting, its window, its bootstrap, its driver and
  `Assets/Resources/DirectTMPSettings.asset`. Fonts are chosen per label now.

### Changed
- `DirectTMP` is a plain API with no global state: `Prepare`, `Apply`, `Load`,
  `LoadFromFile`, `LoadFromBytes`, `Preload`, `ClearCache`.

## [2.0.0]

A rewrite. The package did one thing badly and eleven things nobody asked
for, so the eleven are gone and the one is fixed.

### Fixed
- **Persian and Arabic words came apart in the middle.** Some words looked
  right and most did not, which is the shape of the bug rather than a hint
  about the font.

  Shaping used to emit Unicode *presentation forms* — the legacy
  `U+FE70..FEFF` / `U+FB50..FBFF` blocks — and ask the font whether it had
  them. Modern Persian faces (Vazirmatn, Sahel, Shabnam, IRANSans, Noto Sans
  Arabic) do not: they carry the plain letters and express joining in their
  OpenType tables. So the answer was no, and the whole word was left
  unshaped.

  Words made only of letters that never join to the left — درد, راز, زود,
  دارا, رود — look identical whether they are shaped or not. Those were the
  ones that worked.

  Joined shapes are now read from the font's **own** `GSUB` table and
  registered in the font asset under a codepoint the shaper can emit. The
  shapes were never missing; only the codepoints were.

- **Joining is no longer a question about the font.** A letter's joining
  class comes from Unicode alone, so one missing glyph can no longer change
  the shape of the letter next to it. That single mistake is what made a gap
  in a font for ر show up as a broken ش.

- **Letters Unicode never gave a presentation codepoint to now join.** Most
  of Arabic Extended-A, and a good deal of what Kurdish, Sindhi and the
  African orthographies use, were previously treated as joining nothing.

- **lam-alef (لا) is found two ways** — the font's own `rlig` ligature rules,
  read against the *shaped* glyphs the way OpenType actually applies them,
  and the Unicode codepoints when the font carries those instead.

- **Text is no longer written back into `label.text`.** Shaping happens
  through TextMeshPro's own `ITextPreprocessor`, so nothing is shaped twice,
  nothing is reordered twice, no scene is marked dirty, and reading
  `label.text` gives back exactly the string you set.

- **Rich-text tags survive.** `<b>` no longer comes out as `>b<` on a
  right-to-left line.

### Verified
- The shaper is diffed glyph-for-glyph against **HarfBuzz** over a
  Persian / Arabic / Urdu corpus on five fonts, including one built to have
  no presentation codepoints at all. Every word matches.

### Removed
Eleven windows and about 18,000 lines. The font catalog, coverage badges,
health check, welcome and about windows, the promo and brand packs, the
converter, the fallback-chain editor, the per-label `Direct Font` and
`Direct Text` components, the settings provider, and the Editor-UI
restyling. What is left is one window with a font field and one checkbox.

### Changed
- The whole user interface is **Window ▸ Unity DirectTMP**.
- Settings live in one asset at `Assets/Resources/DirectTMPSettings.asset`.

## [Unreleased]

Planned, in roughly the order they're likely to land. Tracked against the
roadmap in the [README](README.md#-roadmap).

### Planned
- `.ttc` / `.otc` collection support with a face-index picker. The catalog
  already reports the face count and flags that only face 0 is used.
- The rest of `GSUB`: contextual alternates and a font's full ligature set.
  1.2.x reads the joining features — `isol` / `fina` / `init` / `medi` — which
  is what makes a letter connect; the remainder is what makes it beautiful.
- Colour & emoji fonts (COLR / CBDT).
- Variable font axes — weight, width, slant.

## [1.3.0] - 2026-08-06

One font, the whole project, nothing added to anything — and the four project-level
faults that made the same font file work in one project and do nothing in the next.

### Added

- **`Unity DirectTMP ▸ Global Font…` — the whole package in one screen.** Point it at a `.ttf` and every `TextMeshPro - Text (UI)` and `TextMeshPro` in the project is drawn from that file, joined and in reading order where the script needs it, in the Editor, in Play mode and in the build. No component on any GameObject, no prefab touched, no scene modified. Right-clicking a font in the Project window → **Use This Font Everywhere** is the one-click version.

  Two mechanisms, deliberately, because they fail in opposite directions. Every loaded label has its font replaced, so the text is drawn in *your* font — that cannot reach a label that does not exist yet. And the font is registered in TextMeshPro's own project-wide fallback list, so any label anywhere, including ones instantiated in the tenth minute of play and ones inside packages you did not write, resolves characters its own font lacks out of yours. Between them there is no label the override cannot reach.

- **It survives a scene reload, because there is nothing in the scene to lose.** The generated font asset is built at load and never saved to disk, so a scene that stored a reference to it stored a reference to nothing and got `null` back on the next open. That is the whole of the "it disappears when the scene reloads" report, and it was not fixable inside a design that wrote to scenes. The settings live in one asset in `Assets/Resources` and are applied on every load: domain reload, scene open, entering Play mode, an additive scene loaded at runtime. Every path Unity can save through is bracketed, so a scene on disk is byte-for-byte the scene you built whether the override was on or not.

- **Unity's own interface, from the same checkbox.** The project-wide setting can also restyle the menu bar, Hierarchy, Inspector, Project window and Console. Nothing is written to your Unity installation and quitting Unity is still a complete undo. A font somebody chose by hand in the Editor Font window is never overruled.

- **`DirectTMP.RefreshGlobalFont()`, `DirectTMP.ClearGlobalFont()`, `DirectTMP.GlobalFontActive`, `DirectTMP.GlobalFontAsset`** for projects that would rather do it in code, and for the one that instantiates a screenful of prefabs and wants to say so rather than pay for a watcher.

- **`DirectFontDiagnostics`** — the four project-level facts that decide whether a font file can become a dynamic atlas, each with the fix, in the Console once per session and as its own row in the Health Check.

### Fixed

- **"It works in my other project."** The same package, the same font file, the same Unity version, working in one project and doing nothing at all in the next — and never once a difference between the two fonts. A `.ttf` carries no import settings; the `.meta` file beside it does, and that file belongs to the project.

  Four things decide it, none visible from a scene: TMP Essential Resources not imported (`TMP_Settings` is null and there is no material for a generated font to sit on), **"Include Font Data" switched off** on the font importer (Unity keeps the font's *name* instead of its bytes, so TextMeshPro's factory has nothing to rasterize and returns `null`), the importer's **Character** mode set to anything but Dynamic (a fixed bitmap is baked at import and the outlines are gone), and TextMeshPro's distance-field shader not being findable (every generated material is built on a null shader and renders nothing).

  None of them produced a message. `TMP_FontAsset.CreateFontAsset` returned `null`, `DirectFont.Apply` returned quietly, and the label kept whatever font it already had — which looks exactly like a package that did not install. Each is now named in a sentence with the fix in it, once, and the two that are import settings are worked around outright: when TextMeshPro cannot read the imported `Font`, the `.ttf` is read **directly off disk**, which no importer setting can affect. The settings are repaired anyway, because every *other* tool in the project reads the imported asset and cannot work around anything.

- **A generated font asset with no usable material rendered nothing, silently.** TextMeshPro builds one on a cached shader reference that is null in a project whose TMP resources were never imported. The shader is now looked up again by name, and when there genuinely is none the reason is stated rather than left to be deduced from a blank screen.

- **A failed font build said nothing at all.** `DirectFontFactory` swallowed both the null return and any exception. It now reports the actual reason, once per font rather than once per label, with the font as the console context object so clicking the message selects it.

### Changed

- **`DirectText`'s pipeline moved into `DirectTextEngine`, a plain class with no MonoBehaviour.** The component is now the four serialized options and a lifecycle; the work is shared with the project-wide mode, which is what lets the same behaviour reach a whole project without adding a component to anything. Behaviour, serialized field names and the Inspector are unchanged.

- **One editor tick instead of one per label.** Every `DirectText` used to subscribe its own delegate to `EditorApplication.update`, so a screen with two hundred captions was two hundred delegate invocations and two hundred string comparisons on every idle editor frame, forever. They share one ticker and one loop now.

- **The Health Check gained three rows** — the TMP shader, the project-wide font, and font import settings — and the import-settings row fixes every affected font in the project in one click. The project-fonts row stopped repeating what the new one says.

## [1.2.2] - 2026-08-05

The word is the unit, not the letter.

### Fixed

- **One letter's missing glyph still changed the shape of the letter beside it.** 1.2.1 stopped an incomplete form set from disqualifying a letter outright, which was necessary and not sufficient: when a form genuinely is unavailable, the letter reports itself as joining nothing, and every joining decision here reads its neighbours — so the letter *before* it drops out of its initial or medial shape to match. The word then comes apart at a letter that is perfectly fine, and the one that gets blamed is the wrong one. ر has only two forms, so it is the letter a gap most often lands on, which is why every report named ر and none named the ش or the ک that actually changed.

  [RTLTMPro](https://github.com/pnarimani/RTLTMPro) does not have this problem, and comparing the two says exactly why: its joining rules for ر are identical to these, and it never asks the font anything. It emits the presentation forms unconditionally. That is not an option here — a face built for a real shaping engine has none of those codepoints and would draw a row of boxes — but it does say where the line belongs. The question is now asked **once per word** instead of once per letter: a run the font can join all the way through is shaped, a run it cannot is left exactly as typed, and no letter's missing glyph can ever alter a letter that has one. Other words on the same label are unaffected, so one exotic letter cannot flatten a paragraph.

- **The shaper doubted glyphs this package had itself installed.** `DirectFontForms` rasterizes a joined shape by glyph index and writes it into the font asset's character table; the shaper then asked `TMP_FontAsset.HasCharacter` whether it was there. TextMeshPro is the right authority for a codepoint that came out of the font's own cmap and the wrong one for a codepoint we put there by hand — it can answer no for reasons that have nothing to do with the glyph — and a no was never confined to one letter. Forms this package supplied are now known to be present without a second opinion.

- **A top-up that succeeded on the second attempt was never believed.** The first pass for a label can run before TextMeshPro has an atlas or the FontEngine has a face, and fail for that reason alone. `TopUp` retried; the per-label probe cache did not, so a form that arrived later stayed remembered as missing for the rest of the session.

- **A Static font asset failed silently, one glyph at a time.** It cannot grow, so no joined shape can be added to it — which is the likeliest reason a project sees Persian come out unjoined while a font that plainly contains the letters is assigned, and it was invisible from the scene. It is now named, with what to do about it: rebuild the asset as Dynamic, assign the `.ttf`/`.otf` through a Direct Font component, or include U+FB50–FDFF and U+FE70–FEFF in its character set.

## [1.2.1] - 2026-08-05

Two bugs, both of which broke something a long way from where they lived.

### Fixed

- **A gap in a font for one letter came out as a broken *neighbour*, and ر took the blame.** Deciding which presentation forms to shape into was all-or-nothing: if a font could not draw every form a letter has, the letter went out as the bare character. That is the right answer when a font has none of them — a letter drawn plainly connects to nothing, and its neighbours are told so rather than drawing a connecting stroke into empty space. It is the wrong answer for a font with a *hole* in it, and it did not stop at the letter with the hole: a letter that cannot be joined tells the letters around it not to reach for it, so the one before it silently dropped from its initial shape to its isolated one too.

  A right-joining letter — ر ز و د ذ ژ ا — has only two forms, so a single missing codepoint disqualified it. That is why the reports were all about ر: in **شروع** and **کردم**, where a letter follows the ر, the ش and the ک lost their initial shape and the word came apart; in **قبر** and **صبر**, where nothing follows it, there was no following letter to break and the word looked fine.

  A complete set is still preferred, and still preferred wholesale — ی's own forms are dotted and its stand-in's final form is the dotless alef maksura, so mixing the two spells one letter two ways in one word. But when neither set is complete, the shaper now fills the set slot by slot instead of giving up, and the isolated slot can always be filled: the plain letter *is* the isolated shape. Only a letter with no joined form at all still stands alone.

- **A font whose final reh is its ordinary reh reported no final reh at all.** Many faces draw ر, ز, و and د identically standing alone and at the end of a word, so their `fina` lookup names the letter and substitutes it with itself. `DirectFontGsub` read a substitution that moved nothing as no substitution, `DirectFontForms` therefore never registered U+FEAE, and the shaper hit exactly the hole described above. Coverage is now tracked separately from movement: a letter the font *names* in a joining feature has that form, whether or not the glyph changed. A self-substitution still does not count as evidence that a font does any joining, so a font that wires nothing real to the Arabic script comes back saying so, as before.

- **Turning on Outline for one label outlined every label using the same font.** A font asset built from a file is cached per file, so twenty labels using `Vazir.ttf` share one `TMP_FontAsset` — and therefore share its one material, and everything written to it. That is what a shared material means; it became a trap here because `DirectFont` is what put twenty labels on one material in the first place and left them no per-label material to edit. Each label now gets its own copy of the font's material, made up front rather than on first edit — by the time somebody ticks Outline it is far too late to start instancing — and destroyed with the label. The new **Per-Label Material** toggle turns it off for a screenful of labels that genuinely are meant to look identical and change together, which batches better.

## [1.2.0] - 2026-07-30

The font was never missing the shapes. It was missing the codepoints.

1.1.0 and 1.1.1 both took the Unicode presentation forms as the source of
truth: to draw a joined پ you ask the font for U+FB58, and if it has no such
character there is nothing more to be done. Half of that is right — the forms
are the only way to reach a joined letter through a cmap, and they are why
this package can shape Persian at all without a text engine.

The other half was wrong. Those blocks are split: پ چ ژ ک گ ی shape into
U+FB50–FBFF and the rest of the alphabet into U+FE70–FEFF, and a font may
carry one and not the other. Segoe UI does exactly that, which is why the bug
was on every Windows machine. But **Segoe UI can draw a joined peh** — every
font that sets Arabic can, through its OpenType `GSUB` table, which is what a
real shaping engine uses and what the presentation blocks were always standing
in for. The glyphs were there the whole time. Only the address was missing.

So 1.1.1 gave up one letter too early, and `پروژه` came out as a peh standing
alone next to `روژه`. That is the screenshot this release exists for.

### Fixed
- **A font's own joining rules are read, and the missing forms are built from
  them.** Before a label is shaped, `DirectFontForms` asks the font which
  glyph it would use for each letter in each joining position, rasterizes
  those glyphs, and registers them in the TextMeshPro font asset under the
  presentation codepoints the shaper emits. The shaper is unchanged; U+FB58 is
  simply there now. On a font carrying Forms-B and no Forms-A this recovers
  every Persian letter — پ چ ژ ک گ ی and thirty more — and `پروژه`, `پوشه‌ها`
  and `اسکریپت` join in full.
- **ی is no longer stood in for when it does not need to be.** The alef-maksura
  substitution added in 1.1.1 is now the third answer, not the second: the
  font's real farsi-yeh forms are used whenever `GSUB` can name them, so the
  letter is drawn as the font's designer drew it rather than as its nearest
  Arabic relative.
- **The warning says what was tried.** Reaching the "this font cannot join
  these letters" message now means both routes came up empty, and the message
  names which one failed and why — in English, 日本語 and فارسی, in the console
  and in the Inspector.

- **Preserving a label's material no longer renders its strokes at the wrong
  weight.** `Preserve Material` copies the outline, underlay and gradient from
  the old material onto the rebuilt one, and it was copying the shader's scale
  ratios with them. TextMeshPro derives those from the atlas's gradient scale,
  padding and sampling size, and the shader multiplies face dilation, weight
  and outline width by them — so a label that had been showing another font,
  or the same font rasterized differently, drew every stroke too thin. The
  strokes that disappear first are the thinnest in the label, which in Persian
  are the ones that JOIN one letter to the next: the word does not come apart,
  its joins are drawn too faint to see, and the two look identical.
- **A font that cannot set Persian now says so.** The coverage badges answer
  "does this font contain Arabic letters", and a font can pass that and still
  be useless: Arial Unicode MS carries every Persian letter, has no joined
  shapes for any of them and no OpenType rules to derive some, and sets
  `پروژه` as five separate letters no matter what any shaper does. Nothing
  anywhere said so, so the tool looked broken and the font looked fine.
  `DirectFontFile` now reports `ArabicJoining` — whether a font joins through
  the presentation forms, through OpenType, or not at all — and names the
  letters it cannot join. The Direct Font Inspector shows the verdict under
  the badges, in all three languages.

### Added
- **More Fonts** on `DirectFont` — an inline, ordered list of extra fonts, so
  one label can set `پروژه‌ی 敵スポーナー 🎮` from three files. For every
  character the first font in the list that has it supplies that glyph. It
  needed a ScriptableObject before, which is the right tool for fonts you line
  up once and reuse and the wrong one for "this label also needs emoji". Both
  work, and both feed the same table: this list first, then the chain asset.
  `SetMoreFonts(IEnumerable<Font>)` does it from code.
- `DirectFontFileInfo.ArabicJoining`, `.UnjoinableLetters` and
  `.JoinsArabicScript`, with `DirectJoiningSupport` — the verdict above.
- `DirectFontGsub` — reads `GSUB`'s `isol` / `fina` / `init` / `medi` features
  for the Arabic script: lookup type 1 in both single-substitution formats,
  and type 7 extension lookups. Pure C#, bytes in and facts out, bounds-checked
  at every read; a corrupt or hostile font produces an empty answer, never an
  exception. Verified glyph-for-glyph against the reference implementation on
  DejaVu Sans, FreeSerif, FreeSans and Unifont.
- `DirectFontForms.TopUp(TMP_FontAsset)` — the top-up itself, and
  `ReportFor(...)` to ask what it did. Every step of it is allowed to fail: any
  failure leaves the font asset untouched and the shaper falls back to exactly
  the 1.1.1 behaviour, so the worst outcome of this release is the previous one.
- `DirectArabicShaper.JoiningLetters` and `TryGetForms(...)`, so the alphabet is
  stated once rather than in two files that can drift apart.
- Sixteen tests in `DirectFontGsubTests`, over both substitution formats,
  coverage ordering, extension lookups, a font whose joining rules belong to
  another script, and every truncation and single-byte corruption of a font
  that was valid. `SyntheticFont` can now build a font with a `GSUB` table.

### Notes
- Reading `GSUB` needs the font's bytes. Those are available for a font loaded
  from a path, from a `byte[]`, or from a system font, and — in the Editor —
  for any imported font asset. A player build handed a Unity `Font` asset has
  no route to them, and falls back to the presentation forms, which is what
  every version before this one used.

## [1.1.1] - 2026-07-30

The letters Persian adds to the Arabic alphabet are in a different Unicode
block, and fonts do not treat the two alike.

پ چ ژ ک گ ی shape into U+FB50–FBFF. Every other letter — ر و ه س ت ن and the
rest — shapes into U+FE70–FEFF. A font can carry the second block in full and
none of the first, and Segoe UI, which is on every Windows machine, does
exactly that. 1.1.0 asked the font for each form and fell back to the plain
letter when it was missing, which was right as far as it went: no boxes.

But it substituted the letter without telling its NEIGHBOURS, and a neighbour
that still thinks it is joined draws a connecting stroke into a letter that
has none. So `یونیتی` came out as a plain ی, a waw with a tail reaching
towards nothing, a joined ن, another plain ی — six letters and four loose
strokes. Every Persian word with a پ or a ی in it looked shattered, and the
letter that got the blame was, again, ی.

### Fixed
- **A letter the font cannot join now joins nothing.** The joining rules ask
  the font first, so the letter before a plain پ takes its isolated form
  instead of reaching for a connection that will not be there. Unjoined in
  one place, rather than broken in three.
- **ک and ی are stood in for.** Both have shapes in the Arabic block that are
  the same drawing, not merely a similar letter: keheh initial and medial are
  kaf initial and medial, and Persian's dotless isolated and final yeh is
  exactly alef maksura. So on a font like Segoe UI, `یونیتی` and `کاربر` now
  join in full — and a font that has the real Persian forms still gets them.
  پ چ ژ گ have no such stand-in (a beh is not a peh) and stay as they are.
- **The font says so out loud.** `DirectText` names the letters a font cannot
  join, once per font, in the console and in its Inspector, in all three
  languages — because after everything else is right, this is the one thing
  left that still looks like a bug and is not one.

### Added
- `DirectArabicShaper.CanJoin(letter, hasGlyph)` — ask a font whether it can
  set a letter joined up, before blaming the shaper.
- Six more tests in `DirectRichTextTests` over the missing block, the
  stand-ins, and the neighbour rule.

## [1.1.0] - 2026-07-30

The glyphs were there and the words were still wrong.

1.0.1 taught this package's own Editor windows to draw Persian. It did not
teach your labels to, and the bug report that followed is the one this
release exists for: a `Text (TMP)` with a Direct Font on it and a real font
file assigned. No more boxes — and Persian arriving as a row of disconnected
letters running the wrong way.

That is not a font problem, and adding a better font does not fix it.
TextMeshPro hands each codepoint to the font in the order it is stored;
`isRightToLeftText` reverses that order without joining anything. So a label
could have every glyph it needs and still be unreadable, and the package
answered "your font is missing characters" to a question nobody was asking.

### Added
- **`DirectText`** — the component that makes a TMP label read. Drop it next
  to any `TextMeshProUGUI` / `TextMeshPro` and Persian, Arabic, Urdu and
  Hebrew are joined, reordered and aligned. `label.text` still holds the
  string you assigned, in logical order, because the work happens in
  TextMeshPro's own `textPreprocessor` — which also means anything that writes
  to a label is covered without knowing the component exists: a `TMP_Dropdown`
  filling its caption, a localisation package, a coroutine typing one
  character at a time.
- **Wrapped paragraphs read top to bottom.** Reordered text cannot be wrapped:
  reordering makes the LAST word of a paragraph the leftmost thing on the
  line, so a renderer breaking that line into three produces three lines that
  read upwards. `DirectText` lays the text out twice — once shaped and still
  in reading order, so TextMeshPro reports where the lines fall, then once
  more with each of those lines reordered on its own. Every wrapped
  right-to-left label in Unity has this bug and it is invisible until a
  sentence gets long enough to fold.
- **`DirectRichText`** — shaping and reordering over text with markup in it.
  `<b>` and `<color>` survive intact and move with the words they wrap, so the
  opening tag lands at the left end of its span and the closing one at the
  right, swapping over automatically when the span turns around. Letters join
  ACROSS a tag, `<br>` is treated as the line break it is, and a `<` that is
  not a tag is left alone.
- **Fonts with no presentation forms are no longer boxes.** The forms are a
  legacy Unicode block, and the faces a Persian designer actually reaches for
  — Vazirmatn, Noto Sans Arabic — carry the plain letters plus OpenType rules
  and nothing at U+FE70. Shaping into a form such a font has no glyph for
  turns readable-if-unjoined text into tofu, so every form is now checked
  against the font first and falls back to the isolated form, then to the
  letter itself.
- `DirectFont` gained **Shape Text** (on by default), which adds the
  `DirectText` component for you — because "I added Direct Font and gave it a
  font" is exactly the report above, and needing to know about a second
  component was the package's failure, not the user's.
- `DirectTMP.ShapeAll()` for an existing scene, and `DirectTMP.Prepare(text)`
  for text you draw yourself.
- Index maps on the two lower layers: `DirectArabicShaper.Shape` and
  `DirectBidi.Reorder` can now report where every character came from and
  went, which is what lets a tag be put back where it belongs.
- `DirectRichTextTests` — 31 tests over markup, wrapping, the index maps and
  the missing-form fallback.

### Fixed
- **The language dropdown showed Persian backwards on its button.** A popup is
  two text systems, not one: the list that drops down is drawn by the
  operating system, which shapes and reorders on its own, while the button
  that opens it is IMGUI, which does neither. 1.0.0 prepared both, so the list
  read backwards; 1.0.1 prepared neither, so the button did. `DirectTMPPopup`
  now gives each half what it needs, and the Font Catalog's script and sort
  filters use it too.
- A `TMP_InputField`'s own text component is deliberately left alone —
  reordering it would put the caret in the wrong place. Its placeholder is
  shaped as normal.

## [1.0.1] - 2026-07-30

A text tool has to get its own text right.

1.0 shipped with a trilingual editor UI, and the Persian third of it was
unreadable: every label drawn unjoined and in reverse. The first thing a new
user saw was the welcome screen, and on that screen a package that exists to
fix broken text was displaying broken text.

The cause was not the font and not the translation. Unity's IMGUI — which
draws every Editor window, this package's included — does no Arabic shaping
and no bidirectional reordering. It hands each codepoint to the font in the
order it is stored, which for Persian is neither the shape nor the order a
reader needs. Nothing in Unity does this, and nothing in TextMeshPro does it
either.

So the package now does it.

### Added
- **`DirectArabicShaper`** — joins Arabic-script letters up, choosing the
  isolated / initial / medial / final form each letter's neighbours call for.
  Covers the Arabic block plus the letters Persian and Urdu add on top of it
  (`پ گ چ ژ ک ی ...`), the four lam-alef ligatures, the harakat that must not
  break a join, and ZWNJ — which Persian needs for `می‌شه` and `فونت‌ها`, and
  which a shaper written for Arabic alone always misses.
- **`DirectBidi`** — the Unicode Bidirectional Algorithm (UAX #9) over one
  line at a time: Latin runs inside Persian sentences still read forwards,
  numbers stay ascending, trailing punctuation lands on the correct end, and
  brackets are mirrored.
- **`DirectDisplayText`** — the two in the order they have to happen, plus the
  line breaking a wrapped right-to-left paragraph needs. Reordering a
  paragraph and then letting the renderer wrap it produces lines that read
  bottom to top, so lines are broken first, in reading order.
- All three are public, `Runtime`, Unity-free and unit-tested, so a project
  can use them on its own labels — TextMeshPro's `isRightToLeftText` reverses
  without joining, and this is the missing half.
- `DirectTextDisplayTests` — 36 tests over shaping, reordering, wrapping and
  the two text systems the editor draws with.

### Fixed
- **Every Persian string in every window** now renders joined and in reading
  order: the welcome screen, the Font Catalog, the Editor Font window, the
  Health Check, the About box, the Project Settings page, the DirectFont
  Inspector, the coverage badges, the tooltips and the confirmation dialogs.
- **Font names, asset paths and preview text** are prepared too, not just the
  tool's own strings. A font family named in Persian, a folder called
  `فونت‌ها`, and whatever you type into the catalog's shared preview field all
  render correctly — which for a font browser is the entire job.
- **Long paragraphs wrap in the right direction.** `EditorGUILayout.HelpBox`
  cannot be told where to break a line, so the explanations that used it are
  drawn by the package instead.
- **Dropdown lists, the menu bar, right-click menus and modal dialogs are
  left alone.** Unity's editor draws text two different ways: IMGUI draws the
  inside of a window and does no shaping and no reordering, but a Popup's item
  list, a `[MenuItem]` path and an `EditorUtility.DisplayDialog` are handed to
  the operating system, which has a full text stack and does both itself.
  Preparing those does the job twice and undoes it — the open dropdown read
  backwards while the button that opened it read correctly. Every OS-drawn
  surface now goes through `DirectTMPText.Native`, so the assumption is one
  method and one grep.
- **The Fallback Chain window** was the one screen that had never been
  translated. It speaks all three languages now.

### Changed
- Windows mirror their layout when the interface language is right-to-left:
  the header's mascot, accent stripe and version swap ends, cards put their
  mark on the leading side, and paragraphs align to the side the eye starts
  from.
- `DirectTMPText.L()`, `Word()` and `C()` return display-ready text; `Raw()`,
  `WordRaw()` and `For()` return it as stored, for composing. `F()` formats
  and prepares in one call, in that order — reordering a format string first
  would move `{0}` to where the number belongs on screen.

### Repository
- Added `.gitignore` and `.gitattributes`. Both were required by
  `validate_package.py` and neither existed, so CI had been failing two checks
  on every push. `.meta` files are marked `merge=ours`, because a merge
  conflict inside one makes Unity mint a fresh GUID and quietly detach every
  reference to that asset.

## [1.0.0] - 2026-07-30

The rebuild. 0.1.0 was a working component with a menu; this is a tool.

Three things drove it: the package had no identity of its own, it could not
answer the question people install it to answer ("which of my fonts can set
this language?"), and it changed the text in your *game* while leaving the
Unity Editor itself full of empty boxes.

### Added

**Restyle the Unity Editor itself**
- **Editor Font** — point Unity's own interface (menu bar, Hierarchy,
  Inspector, Project window, Console) at any font in the project or installed
  on the machine. A GameObject named `敵スポーナー` or a folder named
  `فونت‌ها` renders as its name instead of as `□□□□□`.
- Nothing is written to the Unity installation and no built-in asset is edited
  on disk — the change lives in memory for the session, so quitting Unity is a
  complete, guaranteed undo.
- A font that cannot draw basic Latin letters, digits and punctuation is
  **refused rather than applied**, because otherwise the menu item that undoes
  the change would itself be unreadable. The refusal lists exactly which
  characters are missing.
- A live preview at the real size, drawn only in the scripts the font actually
  covers, with a size adjustment from −4 to +10 points.
- Detects a Font asset imported with a baked character set and offers to switch
  it to Dynamic in one click.
- `Assets ▸ Unity DirectTMP ▸ Use This Font For The Editor` on any font file.

**Font Catalog**
- Every font in the project and every font installed on the machine in one
  list, with the family and style the foundry wrote into the file, the real
  glyph count, the file size, and per-script coverage.
- Coverage has three states, not two: full, **partial**, and none. Partial is
  the answer for a font that has Arabic but not `پ گ چ ژ` — which cannot set
  Persian, and which a boolean "supports Arabic" flag reports as fine.
- One shared preview field: type your actual UI string once and every font in
  the list renders it at the same time.
- Search across family, style, file name and path; filter by required script;
  sort by name, glyph count, scripts covered or file size.
- Row actions: use for the Editor, apply to the current selection, reveal the
  file.
- Rows outside the viewport are not drawn, so a three-hundred-font list from a
  Windows install still scrolls smoothly.

**Reading font files directly**
- `DirectFontFile` — a small, defensive sfnt reader for `name`, `maxp`, `head`
  and `cmap`. It answers "what is this font called, how many glyphs does it
  have, and does it contain Persian?" without building a single atlas, which is
  what makes a catalog of forty fonts open instantly.
- Handles cmap formats 0, 4, 6 and 12, prefers the full-repertoire subtable
  when a font ships several, resolves format 4 per character (so a codepoint
  mapped to glyph 0 is correctly reported as absent), and reads `.ttc`
  collection headers.
- Every read is bounds-checked; a truncated font or an LFS pointer committed as
  a `.ttf` produces a row that says so instead of an exception.
- `DirectFontScripts` — Unicode ranges, probe characters and preview samples for
  twelve writing systems, plus the pure functions that turn "these codepoints
  exist" into "this font covers Japanese".

**Health Check**
- `Unity DirectTMP ▸ Health Check…` reports what the package can see: the
  TextMeshPro assembly and whether its Essential Resources are imported, how
  many menu items registered, how many project fonts are imported with a baked
  character set, the Editor-font state and the cache state.
- One-click fixes where a fix exists, and a **Copy report** button, because the
  second half of "it doesn't work" is a bug report that has to travel.
- Written specifically to explain the most common report this package gets: a
  missing top-level menu is almost always a compile error, which drops every
  `[MenuItem]` in the assembly at once.

**Brand**
- **Inky**, the mascot: a teal inkwell with a brass nib and three glyph bubbles
  rising out of it (`A`, `あ`, `س`). Drawn in code and rasterized at the
  editor's own DPI, so there is no image to import, compress or blur.
- The **Inkwell** palette — teal ink, deep ink, brass, cream paper, blush,
  night — shared by the editor windows, the product page and the README badges.
- A shared header, card, badge, divider and footer across every window.

**Trilingual editor UI**
- English, 日本語 and فارسی throughout, switchable from
  `Unity DirectTMP ▸ Language` (with a checkmark on the active one) or from
  Project Settings. Guessed from the Editor's own locale on first run.

**Everything else**
- A welcome screen, shown once per version.
- A cross-promotion panel for the sibling tool, one line, dismissible forever
  in one click, absent from the Inspector and from first run.
- `DirectTMPConverter.ApplyFontToSelection` — the catalog's "apply to what I
  have selected", as a single undo step for the whole selection.
- `DirectTMPLog` — one console prefix for everything the package says, and a
  quiet-console setting that never silences errors.
- `Window ▸ Unity DirectTMP` as a second, more familiar door to the three
  windows.
- `CONTRIBUTING.md`, `SECURITY.md`, `.gitignore`, `.gitattributes`, a pull
  request template, a CI workflow, and `validate_package.py` — the package
  check that runs with no Unity licence.

### Changed
- **Every field in the Inspector and on the Settings page now has a
  description**, in all three languages, saying what it does *and* what it
  costs. "Override Settings" now explains that a label with its own settings
  builds its own atlas.
- The Inspector shows what the font file contains — family, glyph count,
  character count, size, coverage badges — above what has been rasterized from
  it so far.
- `package.json` declares `com.unity.ugui`, which is what carries TextMeshPro
  on Unity 6. A project that resolved the package but not TMP was the most
  likely cause of the whole menu being absent.
- The menu tree gained Font Catalog, Editor Font, Language, Health Check and
  Welcome, and is now asserted against the README by a test.
- Console output routes through `DirectTMPLog` instead of ad-hoc
  `Debug.LogWarning` calls with a hand-typed prefix.
- The Settings page groups rasterization, the Editor font, housekeeping and
  about, and is findable by searching Project Settings for "font", "persian",
  "tofu" or "editor font".

### Fixed
- The Project-window context menu offered no way to act on a font file itself.
  It now has *Use This Font For The Editor* and *Inspect This Font*.
- Clearing the cache from the Settings page did not delete the on-disk spool
  files the way the menu item did.

### Requirements
- Unity **2021.3 LTS** or newer (Unity 6.x supported).
- **TextMeshPro 3.0+** (bundled with those Unity releases).
- No other third-party dependencies.

### Notes
- Rasterizing a font file from a raw path or `byte[]` at runtime uses
  TextMeshPro's public path/byte factory on Unity 2022.2+ (TMP 3.2+). On Unity
  2021.3 the package falls back to the low-level FontEngine; for the most
  predictable results on 2021.3, reference the `.ttf` as an imported `Font`
  asset (which is the same file, just referenced as a Unity `Font`).
- Arabic-script text renders glyph-by-glyph; contextual joining-form shaping is
  on the roadmap.
- The Editor Font override is per machine and per project, stored in
  `EditorPrefs`. It is never committed and never affects anybody else on the
  team.

## [0.1.0] - 2026-07-23

The first public release. Everything you need to hand TextMeshPro a font file
directly and have every language the font supports just work.

### Added

**Runtime**
- `DirectFont` — the component you drop next to a `TextMeshProUGUI` /
  `TextMeshPro`. Point it at a `.ttf`/`.otf` and it builds a dynamic font asset
  from the file and applies it to the label. Runs in edit mode too
  (`[ExecuteAlways]`), so the Scene view previews live while you design.
- `DirectTMP` — the small static API: `Load`, `LoadFromFile`, `LoadFromBytes`,
  `LoadSystemFont`, `SetGlobalFont`, `Preload`, `ClearCache`.
- Font sources: an imported `Font` asset, a file path (absolute, or relative to
  `StreamingAssets` / `persistentDataPath`), a raw `byte[]` (e.g. a download),
  or one of the operating system's installed fonts by family name.
- `DirectFontCache` — one dynamic atlas per unique *(source + settings)*, shared
  process-wide, so a screen of 200 labels that all use one font builds exactly
  one atlas. Clearable on scene change to reclaim glyph memory.
- `DirectFontFallbackChain` — a reusable, ordered list of fonts; for every
  character the first font in the chain that actually has the glyph wins.
- `DirectFontSettings` — per-label or project-wide control over sampling point
  size, atlas size, padding and render mode, with safe-range clamping.
- Material preservation — swapping a label's font keeps its outline, underlay,
  gradient and softness instead of resetting to the plain font material.
- A version-tolerant TextMeshPro bridge: uses TMP's public dynamic-font factory
  on every supported Unity version, preferring the path/byte factory where the
  editor provides it (Unity 2022.2+ / TMP 3.2+) and falling back to the
  low-level FontEngine builder otherwise.

**Editor**
- A **Unity DirectTMP** top-level menu: Convert (Selected Objects / Current
  Scene / Whole Project), Fallback Chain…, Font Cache (Show Cache Folder /
  Clear Cache), Settings…, About.
- Batch converter — turns existing TextMeshPro labels that use a baked font
  asset into DirectTMP labels pointing at that asset's source font file, across
  the selection, the open scene, or every Scene and Prefab in the project (with
  a confirmation dialog and progress reporting).
- Custom `DirectFont` Inspector with a live read-out of the built font.
- Project Settings page (**Project Settings ▸ Unity DirectTMP**).
- Fallback Chains window and an About window.
- Project-window context actions: Convert TMP In Folder, New Fallback Chain.

**Package**
- Unity Package Manager layout with `Runtime/`, `Editor/`, `Tests/` and
  `Samples~/` assemblies, assembly definitions, and full `.meta` coverage.
- EditMode tests for the cache-key equality/clamping, the fallback ordering, and
  the path/hash helpers.
- **Multilingual Demo** sample — one scene, one font, twelve languages.
- MIT license, this changelog, and a trilingual (English / 日本語 / فارسی) README.

[Unreleased]: https://github.com/AmirCollider/UnityDirectTMP/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/AmirCollider/UnityDirectTMP/releases/tag/v1.0.0
[0.1.0]: https://github.com/AmirCollider/UnityDirectTMP/releases/tag/v0.1.0
