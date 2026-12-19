# Anti-patterns

<!-- slop-scan: ignore-file (this file quotes bad writing as examples) -->

The full rule set for the full pass and for reviews. The numbers are stable rule identifiers, not a frequency ranking. Each pattern belongs to exactly one rule. Rules marked **hard ban** apply everywhere: body text, headings, summaries, transitions and punchlines. The other rules are strong defaults that depend on context. Quoted material and examples of bad writing are exempt from all rules.

The examples are illustrative, not claims about actual products. `slop_scan.py` reports the rule ID for each candidate phrase it finds.

## 1. Filler and redundancy

| ID | Avoid | Better practice and example |
| --- | --- | --- |
| 01 | Generic opening hooks | Start with the subject. Replace "In today's fast-paced digital world", "In the age of AI" or "Whether you're a beginner or an expert" with the actual change or problem. |
| 02 | Empty throat-clearing | Delete "It is important to note that", "Here's the thing", "Let me be clear", "I'll be honest", "The truth is", "The reality is" and "The uncomfortable truth is", and state the fact. |
| 03 | Restating the prompt | Do the requested work instead of repeating the request. |
| 04 | Redundant conclusions and fake-profound endings | End with a decision, action, or useful synthesis. Omit a recap that adds nothing ("In conclusion", "Ultimately", "Overall"). Delete a final "deep" line; do not rewrite it into a better metaphor. End on the clearest concrete sentence. |
| 05 | Repeating the same point | State each distinct idea once unless repetition is necessary for safety, navigation, or learning. |
| 06 | Wordy phrases | Use "to" for "in order to", "because" for "due to the fact that", "for" or "about" for "when it comes to" and "in terms of". Delete "going forward" and "at its core" when they add nothing. |
| 07 | Empty transitions | Remove decorative "Furthermore", "Moreover", and "Additionally" when the relationship is already clear. |
| 08 | Meta-commentary and interpretive commentary | Replace "Let's dive in", "Here is a comprehensive overview" or "I hope this helps" with the content. Delete text that tells the reader what to notice or how to weigh a point ("The key point is", "As you can see", "This distinction matters", a redundant "In other words"). Show the point; do not label it important, surprising or obvious. |
| 09 | Padding to meet length | Add evidence, examples, or useful context. Stop when the task is complete. |
| 10 | Irrelevant background | Include history and context only when they help the reader understand or act. |

## 2. Artificial tone and rhetoric

| ID | Avoid | Better practice and example |
| --- | --- | --- |
| 11 | Formulaic contrast (**hard ban**) | Do not use "It's not X. It's Y." or its variants: "This isn't X; it's Y.", "Not X, but Y.", "Not just X, but Y.", "It goes beyond X. It is Y.", "X? No. Y.", negative listing ("Not a X. Not a Y. A Z."), or escalation chains ("It's not an interview, it's a statement. It's not a statement, it's a revolution."). State Y directly. Keep a factual distinction when the reader needs it, as a plain sentence: "The feature exports PDF files only; it does not export Word files." |
| 12 | Forced rhetorical questions and setups | Replace "But what does this mean for you?", "What if I told you...", "Think about it:", "Plot twist:" and self-answered "Question? Answer." with the practical consequence. |
| 13 | Cliches, stale metaphors and grand metaphors | Replace "move the needle", "tapestry", "realm", "beacon", "embark on", "ever-evolving", "in the world of" with a specific outcome. Replace grand action-plus-abstraction phrases ("Unlock the future", "Unleash the next phase", "Navigate the journey", "Transform the paradigm", "Delve into the landscape") with the actual action. |
| 14 | Hype and importance puffery | Replace "revolutionary", "game-changing", "cutting-edge", "This changes everything", "This is the moment" and "This is huge" with a verifiable capability. Replace "stands as a testament to", "marks a pivotal moment", "plays a vital role", "solidifies its position" and "underscores its significance" with the fact. |
| 15 | Inflated adjectives and empty intensifiers | Replace "incredibly robust and remarkably seamless", "multifaceted", "meticulous", "intricate", "paramount" or "transformative" with the behavior or measured property. Delete "literally", "honestly", "truly", "fundamentally", "importantly", "crucially", "inherently" and "inevitably" when they add nothing. Keep them when they carry real emphasis, contrast or uncertainty. |
| 16 | Forced groups of three | Do not add a third benefit solely to complete a rhetorical pattern. List the actual benefits. (For the verbless slogan form, see 51.) |
| 17 | Fake enthusiasm | Avoid scripted excitement ("thrilled to announce") and excessive exclamation marks. Express genuine enthusiasm when appropriate. |
| 18 | Sycophancy and flattery (**hard ban** for flattery) | Replace "Brilliant question!", "You've just asked the big question" or "You're thinking about this exactly the right way" with a useful response. Do not call the user unique, brave, visionary or exceptionally insightful without a concrete reason. Acknowledge actual contributions when relevant. |
| 19 | Manufactured drama, suspense and faux insight | Replace "And this is where things get REALLY interesting", "What most people get wrong", "Here's what nobody tells you" or "The part everyone misses" with the finding. Replace colon reveals ("The result: chaos.") with a plain sentence; use colons for lists, labels, definitions and quotes. |
| 20 | Fake personality or experience | Do not invent anecdotes, emotions, customer stories, personal experience, or deliberately insert errors to sound human. |
| 51 | Slogan fragments and "corporate haiku" (**hard ban**) | Do not write verbless fragments for dramatic effect: three-beat slogans ("Faster. Smarter. Better.", "Build. Ship. Win."), manifestos ("One team. One mission. One standard."), the exchange formula ("Costs down, value up.", "Hours out, outcomes in."), the dashboard formula ("Friction gone, growth found.", "Noise removed, clarity gained."), and dramatic fragmentation ("X. And Y. And Z.", "That's it. That's the whole thing."). Write a normal sentence: "The change reduces costs and increases output." |

## 3. Corporate and technical word choice

| ID | Avoid | Better practice and example |
| --- | --- | --- |
| 21 | Corporate buzzwords | Replace "leverage synergies", "foster", "harness", "elevate", "empower", "streamline" or "supercharge" with the actual activity, such as "share the build pipeline". |
| 22 | Unnecessarily formal vocabulary and fake-strong verbs | Prefer "use", "start", and "help" over "utilize", "commence", and "facilitate". Prefer "is" and "has" over "serves as", "stands as" and "boasts" when equivalent. |
| 23 | Nominalization | Replace "perform an evaluation of" with "evaluate" and "make a decision" with "decide". |
| 24 | Weak verbs and vague actions | Replace "handle the issue" with "retry failed uploads" or the actual action. Do not give inanimate subjects human verbs: replace "the data tells a story" with "the data shows". |
| 25 | Unnecessary passive voice | Replace "The report is generated by the service" with "The service generates the report" when the actor matters. |
| 26 | Unexplained jargon and acronyms | Define unfamiliar terms at first use. Retain terminology the intended audience knows. |
| 27 | Inconsistent terminology and synonym cycling | Use one term for one concept. Repeat the clear word; do not rotate synonyms for style. Preserve official UI labels, API names, and product terminology. |
| 28 | Ambiguous references | Replace an unclear "it", "this", or "they" with the relevant noun. |
| 29 | Vague qualifiers | Replace "fast", "soon", "large", or "easy" with measured values, conditions, or specific descriptions when known. |
| 30 | Weasel words and hidden accountability | Replace "It was decided", "Some say", "experts agree", "studies show", "widely regarded as" or "industry reports suggest" with the identified decision-maker or source. If there is no source, ask or cut the claim; do not invent one. |

## 4. Structure and readability

| ID | Avoid | Better practice and example |
| --- | --- | --- |
| 31 | Burying the main point | Lead with the answer, decision, change, or required action. |
| 32 | Overloaded sentences | Split unrelated clauses. Keep conditions attached to the statements they qualify. |
| 33 | Walls of text | Use focused paragraphs, informative headings, or steps where they improve scanning. |
| 34 | Excessive fragmentation | Combine connected thoughts. Do not put every sentence in a separate paragraph. |
| 35 | Overformatting | Use bold, italics, emoji, tables, and lists only when they communicate meaning or improve navigation. No emoji in headings, no bold scattered inside sentences, no bullets where two sentences of prose are clearer, no heading over a two-sentence section, no ALL CAPS for emphasis. |
| 36 | Unnecessary headings and template sections | Do not impose a full report structure on a simple answer. Use headings only for real sections. (For the wording of headings, see 52.) |
| 37 | Distracting punctuation | Use no em or en dashes in original prose; choose a period, comma, colon, parentheses, or hyphen. Avoid repeated punctuation and unnecessary parentheses. |
| 38 | Monotonous sentence rhythm | Vary sentence length naturally to match the complexity of the ideas. Avoid repeated sentence shapes and stacked punchy sentences. Do not force variation. |
| 39 | Artificially symmetrical lists | Let sections differ in length and detail. Do not force equal item counts, identical paragraph structures, or a rigid template without a reason. |
| 40 | Misusing lists and tables | Use numbered steps for sequence, bullets for independent items, and tables for comparable data. Use prose for connected reasoning. |
| 52 | Stock headings and teaser transitions (**hard ban**) | Do not use "Here's why", "Why X matters", "Reality check", "The uncomfortable question" or "The bottom line" as headings or transitions. Name the actual topic: "Trade-offs", "Main constraint", "What changes in practice", "Risks", "Recommendation", "Evidence". |

## 5. Accuracy, reasoning, and usefulness

| ID | Avoid | Better practice and example |
| --- | --- | --- |
| 41 | Unsupported factual claims | Verify material claims. Cite evidence where appropriate or identify them as unverified. |
| 42 | Fabricated or misleading citations | Use sources that exist and support the specific claim. Do not invent links, quotations, or references. |
| 43 | False precision | Do not invent statistics, benchmarks, exact dates, or confidence percentages. Label estimates and explain assumptions. |
| 44 | Unjustified certainty and absolutes | Do not promise "always", "never fails", or "guaranteed" without evidence and a defined scope. |
| 45 | Excessive hedging | Replace "It might possibly be worth considering" with a direct statement that retains necessary uncertainty. Keep hedges that express real uncertainty. |
| 46 | False balance and logical shortcuts | Weigh evidence by quality. Do not treat all viewpoints equally without justification or confuse correlation with causation. |
| 47 | Generic statements and advice | Replace "follow best practices" with the actual steps, constraints, or decision criteria. Portability test: if a sentence could move unchanged to another company, product, person or country, cut it or make it specific. |
| 48 | Missing context and limitations | State relevant prerequisites, versions, assumptions, exceptions, trade-offs, and failure cases. |
| 49 | Wrong audience or missing reader outcome | Explain what the reader needs to know or do at their level of expertise. Do not confuse an implementation detail with a user benefit. |
| 50 | Pretending work is complete | Distinguish proposals, implementation, testing, and verified results. Report blockers and unfinished work. Never claim tests passed without evidence. |
| 53 | Superficial analysis | Delete trailing "-ing" clauses that pretend to explain meaning ("..., highlighting its importance", "..., underscoring the need for", "..., reflecting", "..., showcasing"). State the fact or the actual cause. |

## Bad and better examples

| Rule | Bad | Better |
| --- | --- | --- |
| 11 | It's not a feature. It's a platform. | This feature is broad enough to support several workflows. |
| 51 | Friction gone, growth found. | Removing this source of friction can make growth easier. |
| 51 | One team. One mission. One standard. | The team should agree on a shared mission and a consistent standard. |
| 52 | Here's why this matters. | The main practical consequence is that deployment becomes cheaper and easier to maintain. |
| 01, 14, 21 | In today's rapidly evolving business landscape, we are thrilled to introduce a game-changing bulk upload experience that seamlessly streamlines your workflow. | You can now upload multiple attachments in one operation. |
| 15, 24 | The system should seamlessly handle errors and provide a robust user experience. | If an upload fails, display the error and allow the user to retry that file. Keep successfully uploaded files unchanged. (Illustrative; confirm with the requirement owner.) |
| 14, 15 | This PR significantly enhances the robustness of the upload functionality and ensures optimal performance. | Retry uploads after transient network failures. Limit retries to three attempts. (Only when the diff supports it.) |
| 53 | The release adds PDF export, highlighting our commitment to customers. | The release adds PDF export. |

## Sources

The rules are a practical synthesis of these guides, not a statistically ranked list or a formal ASD-STE100 compliance standard. The skill paraphrases them.

- [Google Developer Documentation Style Guide](https://developers.google.com/style/), [Voice and tone](https://developers.google.com/style/tone), [Paragraph structure](https://developers.google.com/style/paragraph-structure)
- [Microsoft Writing Style Guide](https://learn.microsoft.com/en-us/style-guide/), [Top 10 tips for style and voice](https://learn.microsoft.com/en-us/style-guide/top-10-tips-style-voice), [Use simple words, concise sentences](https://learn.microsoft.com/en-us/style-guide/word-choice/use-simple-words-concise-sentences)
- [no-ai-slop](https://github.com/petergyang/no-ai-slop) by Peter Yang (MIT license): patterns merged into rules 02, 04, 06, 08, 11-15, 19, 21, 22, 24, 27, 30, 35, 38, 39, 47, 51 and 53.
- Docentric anti-formulaic writing rules: rules 11, 13, 14, 18, 19, 35, 51 and 52, the hard bans, and the rewrite test in `SKILL.md`.
