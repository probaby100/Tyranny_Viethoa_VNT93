# Tyranny — AI Translation Guide & Localization Bible (v2 Official Canon)

> **Status:** **Locked Official `v2`** for Step 4 (`/goal` + `/swarm`). All workers MUST strictly obey every rule below without deviation. Only the Queen (`Neon Extra High`) may modify `Thu_vien_thuat_ngu_AI.json`.

---

## 1. Architecture, Scope & Swarm Governance (Technical Core — EN)

- **Target Title:** *Tyranny* (`v1.2.1.160`, Unity `5.4.4p4` Mono 2.0 / `.NET 3.5`, pure NGUI).
- **Base Game (STRICTLY 100% READ-ONLY):** `d:\Tyranny` (`11,329` files guarded by `verify_readonly.py`).
- **Active Workspace:** `c:\Users\tuyen\OneDrive\Desktop\12 Tyranny`
- **Corpus Scope:** `1,227` merged `.stringtable` tables (`50,322` entries / `50,151` non-empty across `Data\data` + `Data\data_vx2`) + `212` `credits` `<localized_text>` role headers (`179` unique).
- **Runtime Delivery:** Zero-touch RAM injection (`UnityDoorstop v4 x64` + `Harmony 2.x net35`), live switching across **3 display modes** (`Dịch 100%`, `Dịch 50%`, `English`) and **2 font packs** (`Lora_VH` patched original + `Be Vietnam Pro`).
- **Model Pinning & Glossary Governance (`/swarm` Step 4):**
  - **Queen (Coordinator / Master QA):** Locked to **Neon Extra High** (`gemini-4-neon-xhigh`). **ONLY the Queen** may edit `Thu_vien_thuat_ngu_AI.json` and re-sync `Thu_vien_thuat_ngu.xlsx`.
  - **Workers (Translators / Verifiers):** Locked to **Neon High**. Workers MUST NOT directly mutate `Thu_vien_thuat_ngu_AI.json`; when a glossary entry feels inaccurate in live dialogue context, Workers report a structured escalation note to the Queen (`term_en`, `file#id`, `observed_context`, `proposed_fix`).
- **Two-Layer Style Inheritance:**
  - **Layer 1 (Universal Technical & Anti-MT Core):** Natural spoken cadence (`~1.05×–1.13×` EN character length in dialogue), UTF-8 NFC, modern Vietnamese tone placement (`hóa`, `thủy`, `tòa`, `khóa`), standard quotes (`"..."`, never `« »`), logical punctuation outside single quotes (`'.` / `',`), zero self-censorship of source profanity/darkness, zero Gen-Z memes, hard-ban universal MT clichés (`chết tiệt`, `quái gì`, `cái quái`, `quái nào`, `"một cách + adj"` calques), pure System UI addresses the player as `bạn`.
  - **Layer 2 (Universe Style Profile — Terratus / The Tiers):** Bronze-Age-to-Iron-Age Dark Imperial Law Fantasy (Roman/Legalist cold majesty, edicts, legions, conquest). Strictly isolated from *Disco Elysium* (`modern_noir_realist`) and *Pillars of Eternity* (`eora_pillars_of_eternity`).

---

## 2. Dual-Edition Rules (`Dịch 100%` vs `Dịch 50%`)

| Category | `Dịch 100%` (`vi100`) | `Dịch 50%` (`vi50`) | Vietnamese Example (`vi100` vs `vi50`) |
| :--- | :--- | :--- | :--- |
| **Personal Proper Names** | Keep original (`Kyros`, `Tunon`, `Graven Ashe`, `Bleden Mark`, `Cairn`, `Sirin`, `Barik`, `Lantry`, `Verse`, `Eb`); use locked epithets `Kills-in-Shadow` → `Sát Ảnh`, `The Voices of Nerat` → `Ngàn Tiếng Nerat` | Keep 100% English (`Kills-in-Shadow`, `The Voices of Nerat`) | `vi100`: *"Ngàn Tiếng Nerat đang dòm ngó."*<br>`vi50`: *"The Voices of Nerat đang dòm ngó."* |
| **Titles & Ranks** | Translate cleanly (`Overlord` → `Chúa Tể`, `Archon` → `Chấp Chính`, `Fatebinder` → `Phán Quan Định Mệnh`, `Adjudicator` → `Đấng Phán Xét`) | Keep English canon titles (`Overlord`, `Archon`, `Fatebinder`, `Adjudicator`) | `vi100`: *"Phán Quan Định Mệnh, ta có lệnh từ Chúa Tể."*<br>`vi50`: *"Fatebinder, ta có lệnh từ Overlord."* |
| **Factions & Orders** | Translate canonically (`The Disfavored` → `Quân Đoàn Thất Sủng`, `Scarlet Chorus` → `Hợp Xướng Đỏ`, `Vendrien Guard` → `Vệ Binh Vendrien`, `Forge-Bound` → `Hội Rèn Ma Pháp`) | Keep English faction names with **ZERO bilingual tautologies** (never write `Quân đoàn Disfavored Legion` or `Hội Sages' Guild`) | `vi100`: *"Bọn Hợp Xướng Đỏ tràn vào rồi!"*<br>`vi50`: *"Bọn Scarlet Chorus tràn vào rồi!"* |
| **Regions, Cities & Landmarks** | Translate descriptive names (`Blade Grave` → `Mộ Kiếm`, `Stone Sea` → `Biển Đá`, `Burning Library` → `Thư Viện Cháy`, `Oldwalls` → `Cổ Thành`, `Spire` → `Tháp Đỉnh`), keep proper roots (`Vendrien's Well` → `Giếng Vendrien`, `Lethian's Crossing` → `Ngã Tư Lethian`) | Keep English (`Blade Grave`, `Stone Sea`, `Burning Library`, `Oldwalls`, `Spire`, `Vendrien's Well`, `Lethian's Crossing`, `The Tiers`) | `vi100`: *"Cổ Thành vươn bóng qua Ngã Tư Lethian."*<br>`vi50`: *"Oldwalls vươn bóng qua Lethian's Crossing."* |
| **Edicts, Magic Sigils, Skills, Stats, Afflictions, Items** | Translate 100% cleanly (`Edict of Storms` → `Sắc Lệnh Bão Tố`, `Sigil of Fire` → `Ấn Phù Lửa`, `Might` → `Sức Mạnh`, `Finesse` → `Tinh Xảo`, `Armor Penetration` → `Xuyên Giáp`, `Stunned` → `Choáng`) | Keep English gameplay/item/skill/stat/affliction terms (`Edict of Storms`, `Sigil of Fire`, `Might`, `Finesse`, `Armor Penetration`, `Stunned`) | `vi100`: *"+10 Xuyên Giáp, gây Choáng trong 4 giây."*<br>`vi50`: *"+10 Armor Penetration, gây Stunned trong 4 giây."* |
| **Ordinary Spoken Lowercase Nouns** | Translate naturally | **MUST ALSO translate naturally into Vietnamese!** Never leave everyday words (`sword`, `armor`, `mage`, `scholar`, `champion`, `justice`, `law`, `peace`, `war`, `blood`, `stone`, `fire`) in English inside spoken prose unless explicitly tagged as a game mechanic/stat! | `vi50` ✅: *"Hắn là một học giả dày dạn."*<br>`vi50` ❌: *"Hắn là một scholar dày dạn."* |
| **Parenthetical Glosses & Tautologies** | **0** `(English)` parentheticals in prose | **0** bilingual tautologies (`Tháp Mountain Spire` ❌ → `Mountain Spire` ✅; `Cổ Thành Oldwalls` ❌ → `Oldwalls` ✅) | Strict QA error if violated. |

---

## 3. Technical Tag, Placeholder & Gender Safety Rules (100% Strict — EN)

### 3.1. Immutable Tags (NEVER translate, rename, or drop)
1. **Hover Links (`[url=...]`):**
   - **`[url=glossary:<en_key>]Display Text[/url]`** (`20,660` occurrences, `147` unique keys):
     - **NEVER modify or translate `<en_key>`** (our Harmony `Terminology.GetGlossaryEntryByName` English Alias Fallback resolves original keys seamlessly in all 3 modes!).
     - **ONLY translate `Display Text`** between `]` and `[/url]`.
     - Example: `[url=glossary:burning library]Burning Library[/url]`
       - `vi100`: `[url=glossary:burning library]Thư Viện Cháy[/url]`
       - `vi50`: `[url=glossary:burning library]Burning Library[/url]`
   - **`[url=lore:<identifier>]Display Text[/url]`** (`455` occurrences, `119` unique identifiers):
     - **NEVER modify `<identifier>`** (maps to invariant `LoreEntry.Identifier`).
     - **ONLY translate `Display Text`**.
2. **Dynamic Engine Tokens (`GameUtilities.ReplaceTokens` & `ConditionalizedTokens`):**
   - Keep **100% exact spelling and brackets**:
     - `[Player Name]` (`310` uses)
     - `[Player Title]` (`7` uses — dynamically resolves to Fatebinder / Archon title by Act)
     - `[Plainsgate]` (`127` uses — dynamically resolves to `Plainsgate` or `Halfgate` from Conquest choice!)
     - `[Power]` (ConditionalizedToken by Act)
     - `[Player Herald]`, `[Player Race]`, `[Player Subrace]`, `[Player Class]`
     - `[ALLIED FACTION]`, `[ALLIED FACTIONS]`, `[ENEMY FACTION]`, `[ENEMY FACTIONS]`
     - `[Slot 0]`..`[Slot 3]`, `[SkillCheck 0]`..`[SkillCheck 3]`
3. **Format Placeholders (`string.Format`):**
   - Exact parity required for `{0}`..`{7}`, `{0:###0}`, `{1:00}`, `{2:00}` (`959` entries).
   - **Natural Vietnamese SVO Reordering (MANDATORY):** You MAY and SHOULD reorder placeholder positions to obey natural Vietnamese grammar without altering placeholder indices:
     - `{1} killed {0}.` → `{1} đã hạ gục {0}.` (`{1}` = kẻ giết, `{0}` = nạn nhân!)
     - `{2} deals {1} damage to {0}.` → `{2} gây {1} sát thương lên {0}.` (`{2}` = người đánh, `{1}` = sát thương, `{0}` = mục tiêu!)
     - `[url=glossary:subterfuge]Subterfuge[/url] required: {0}.` → `Cần [url=glossary:subterfuge]Mưu Mẹo[/url]: {0}.` (`vi100`) / `Cần [url=glossary:subterfuge]Subterfuge[/url]: {0}.` (`vi50`).
     - `{0} Chance` → `Tỷ lệ {0}` (never `{0} Tỷ lệ`!).
     - `"{0} {1}"` / `"[Player Title] [Player Name]"` → Keep natural Vietnamese title-before-name order: `"[Player Title] [Player Name]"` works cleanly in Vietnamese (*"Phán Quan Định Mệnh [Player Name]"* / *"Fatebinder [Player Name]"*), while possessive/clause contexts like `"The [Player Title] is trying to say that he..."` should read smoothly as `"[Player Title] đang muốn nói rằng..."` (Male: `ông ấy` / `anh ấy` / `ngài ấy`, Female: `bà ấy` / `chị ấy` / `cô ấy`).
4. **Newlines & Escapes:** Preserve `\n` / `\r\n` paragraph breaks and quote pairing (`"..."` for spoken dialogue; unquoted prose for narration — `UIConversationManager.ProcessSpeakerText` parses `"` to color spoken lines vs. narration!).
   - **CRITICAL ENGINE RULE:** NEVER use curly quotes `“` `”` or guillemets `« »` in dialogue where ASCII `"` delimits spoken speech vs. narrative action! Always use standard straight double quotes `"..."` so Tyranny's dialogue highlighter renders narration and speech in the right colors.
5. **Translatable Brackets (NOT system tags — MUST translate!):**
   - Stage directions, player action choices, audio barks, and Conquest prefixes enclosed in `[...]` ARE human-readable text and **MUST be translated**:
     - `[Leave]` → `[Rời đi]` · `[Attack]` → `[Tấn công]` · `[Lie]` → `[Nói dối]` · `[Bluff]` → `[Hù dọa]` · `[Kill]` → `[Giết]`
     - `[Glare silently.]` → `[Lặng lẽ trừng mắt.]` · `[Say nothing.]` → `[Không nói gì.]` · `[Shrug]` → `[Nhún vai]`
     - `[Conquest]` → `[Chinh Phạt]` (`vi100`) / `[Conquest]` (`vi50`) · `[Conquest Decision]` → `[Quyết Định Chinh Phạt]` (`vi100`) / `[Conquest Decision]` (`vi50`)
     - `[Pained grunt.]` → `[Tiếng rên đau đớn.]` · `[Sirin singing]` → `[Tiếng hát của Sirin]`

### 3.2. Gender Handling (`Male` / `Female` / `Neuter`)
- **Engine Reality:** `Gender` enum has `Male = 0`, `Female = 1`, `Neuter = 2`. Character Creation offers **Male** and **Female** Fatebinders only (`Neuter` is non-playable/inanimate).
- **Dual Vietnamese Output (`default` & `female`):**
  - Every entry supports `vi100_default` (Male Fatebinder), `vi100_female` (Female Fatebinder — leave empty `""` ONLY when identical to `vi100_default`), and `vi50_default`, `vi50_female`.
  - All **`251`** EN `FemaleText` entries MUST have distinct Male/Female Vietnamese translations.
  - All **`11,848`** entries flagged with `gendered_hint_langs` (`de`/`fr`/`ru`/`pl`) MUST be carefully checked: whenever the Vietnamese translation uses a gendered pronoun/address (`anh/chị`, `ông/bà`, `cậu/cô`, `hắn/ả`, `thằng/con`, `người anh em/người chị em`, `thưa ngài/thưa bà`, `nhà bảo trợ nam/nữ`), populate BOTH `default` (Male) and `female` (Female)!
  - **VO Safety:** Our RAM mod leaves `CurrentLanguage = "english"` and NEVER mutates `FemaleVersionExists`, guaranteeing English voice acting never mutes when Vietnamese `FemaleText` is active.

### 3.3. Glossary Title Uniqueness (0 Collisions)
- Every title fed into `Game.Terminology.BuildEntries()` (`cyclopedia.stringtable`, `factions.stringtable`, `characters.stringtable`, `gui.stringtable`) MUST be **100% case-insensitively unique** in BOTH `vi100` and `vi50` so `UIDebug.LogOnScreenWarning("Duplicate Glossary entry")` never fires.

---

## 4. Phong Cách Ngôn Ngữ *Tyranny* (Hồ Sơ Vũ Trụ Terratus / The Tiers)

### 4.1. Phân tầng giọng văn 4 bậc (T1 – T4)
- **T1 — Thô ráp / Dã chiến / Tàn bạo:** Lính Scarlet Chorus, cướp bóc, Beastmen (*Kills-in-Shadow*), tù nhân, lính tráng cộc cằn. Gọn, gắt, thô thật, giữ nguyên chửi thề/tàn độc của nguyên tác.
- **T2 — Đời thường / Sắc sảo / Thực dụng:** Dân thường The Tiers, thương nhân Lethian's Crossing, *Verse* (châm biếm, bất cần), *Eb* (thẳng thắn, bất phục), *Sirin* (mỉa mai, phòng vệ). Tự nhiên, có nhịp nói đời thực.
- **T3 — Nghiêm mật / Quân kỷ / Học thuật / Pháp trị:** *Barik* (quân nhân kỷ luật, cứng nhắc), *Lantry* (học giả già uyên bác, hơi dài dòng có duyên), các sĩ quan Disfavored, Forge-Bound, Sages, lời thoại công vụ của Fatebinder. Mạch lạc, đanh thép, dùng từ pháp lý – quân sự chuẩn xác.
- **T4 — Đế chế uy nghiêm / Sắc lệnh / Cổ sử:** Tuyên cáo Sắc lệnh (*Edict*), *Tunon the Adjudicator*, *Graven Ashe* (uy nghi lão tướng), *The Voices of Nerat* (rùng rợn, biến ảo đa giọng), *Bleden Mark* (lạnh lẽo, kiệm lời chết chóc), màn chiếu kết game & Conquest. Trang trọng, sắc lạnh, tuyệt đối không sến sẩm kiểu tiên hiệp/kiếm hiệp.

### 4.2. Chính sách `vị` / `viên` / kính ngữ & Chống Hán-Việt kiếm hiệp
- **Chính sách `vị` / `viên` (riêng cho Terratus):**
  - **Xóa bỏ:** Không dùng `viên` hành chính dịch máy (*viên lính* → *người lính / tên lính*; *viên sĩ quan* → *sĩ quan*; *viên thư ký* → *thư lại*); không gắn `vị` sáo rỗng trước lính tráng, dân thường, phản quân, hay trong câu mỉa mai.
  - **Được dùng có chọn lọc:** Giữ `vị` / `Ngài` / `Bệ Hạ` khi nhân vật tỏ lòng tôn kính trang nghiêm hoặc khiếp sợ trước **Kyros** (*Chúa Tể Kyros*), **Tunon** (*Ngài Tunon*), các **Archon**, hoặc dùng ngôn từ trịnh trọng của Tòa Án Định Mệnh.
- **Bảng tránh từ kiếm hiệp & dịch máy phổ quát:**
  - ❌ **Cấm tuyệt đối:** `chết tiệt`, `quái gì`, `cái quái`, `quái nào`, `một cách [tính từ]` (trừ nghĩa danh từ *"một cách để..."*), `tại hạ`, `các hạ`, `đạo hữu`, `bằng hữu`, `bổn tọa`, `tiểu nhân`, `thiên hạ`, `phàm trần`, `đại họa`, `đa tạ`.
  - ✅ **Thay bằng tiếng Việt tự nhiên / pháp trị sắc bén:** `khốn kiếp / chết bầm / mẹ kiếp` (theo đúng sắc thái nhân vật), `cái gì thế này / thứ gì`, `cảm ơn / đa tạ` → `cảm ơn / ghi ơn`, `bằng hữu` → `bạn / chiến hữu / đồng đội`, `thiên hạ` → `khắp cõi / khắp Terratus`, `đại họa` → `tai họa / thảm họa`.

---

## 5. Ma Trận Xưng Hô Chính Thức (v2 — Khóa Toàn Dự Án)

> **Nguyên tắc khóa đồ thị hội thoại:** Mọi lời thoại PHẢI đọc và dịch theo chuỗi `FromNodeID → ToNodeID` liên tiếp. Không được nhảy từ thân mật/lịch sự sang `mày – tao` giữa chừng trừ khi node hiện tại hoặc node cha gần nhất có cờ **`HOSTILITY_FLIP`** (`SetIsHostile`, `AIForceAttack`, `SetTeamRelationship(Hostile)`, cãi vã trở mặt rõ ràng). Khi hoàn toàn thiếu ngữ cảnh người nghe (bark lẻ/UI), dùng cặp trung tính đúng tính cách.

| Nhân vật (Speaker) | Vai trò / Tính cách | Xưng hô với Fatebinder (Thân thiện / Trung lập — Khóa v2) | Xưng hô với Fatebinder (Thù địch / `HOSTILITY_FLIP`) | Ghi chú giới tính Fatebinder (Nam / Nữ) |
| :--- | :--- | :--- | :--- | :--- |
| **Fatebinder (Player)** | Chấp pháp viên của Tunon, trẻ tuổi nhưng nắm quyền sinh sát | Với cấp trên/Archon: `tôi – ngài` (lịch sự) hoặc `ta – ông/ngài` (ngạo mạn). Với đồng đội: `tôi – cô/anh/ông` (linh hoạt theo thái độ). Với cấp dưới/dân: `ta – ngươi` (uy nghiêm) hoặc `tôi – anh/cô/ông/bà` (hòa nhã). | `ta – ngươi` / `tao – mày` (khi đe dọa/xử trảm) | Tùy biến theo giới tính người nghe; khi NPC nhắc tới Fatebinder ở ngôi thứ 3 dùng `anh ấy/ông ấy/hắn` (Nam) ↔ `chị ấy/cô ấy/bà ấy/ả` (Nữ). |
| **Verse** (Nữ) | Scarlet Fury — bốc đồng, châm biếm, thẳng thắn | `tôi – cậu` (Nam) / `tôi – cô` hoặc `tôi – cậu` (Nữ), đôi lúc gọi trêu `sếp / Phán Quan` | `tao – mày` | Phân biệt Nam/Nữ ở các câu trêu chọc và ngôi thứ 3 (`anh ấy/gã` ↔ `cô ấy/ả`). |
| **Barik** (Nam) | Chiến binh Disfavored kỷ luật, bị hàn chết trong bộ giáp sắt | `tôi – ngài` (Nam) / `tôi – bà` hoặc `tôi – ngài` (Nữ — giữ thống nhất `ngài` cho chức vị, riêng `sir/ma'am` dùng `thưa ngài` / `thưa bà`) | `ta – ngươi` / `tôi – kẻ phản bội` (lạnh lùng, không chửi bậy chợ búa) | Nghiêm túc, tôn trọng quân kỷ và danh dự phương Bắc. |
| **Lantry** (Nam, lớn tuổi) | Học giả già School of Ink and Quill — uyên bác, điềm đạm, hóm hỉnh | `tôi – ngài` (trang trọng) hoặc `tôi – cậu/cô` (khi thân thiết), không dùng `lão phu` kiếm hiệp | `tôi – anh/cô` lạnh nhạt hoặc `ta – ngươi` thất vọng | Lớn tuổi hơn Fatebinder rõ rệt; giữ nét học giả lịch lãm, hóm hỉnh. |
| **Kills-in-Shadow** (Nữ, Beastwoman) | Thợ săn tộc Shadowhunter — bản năng, khát máu, tôn thờ kẻ mạnh | Câu ngắn dứt khoát kiểu Beastmen: tự xưng `ta` (hoặc `Sát Ảnh`), gọi Fatebinder là `ngươi` / `Thủ Lĩnh` (`Alpha`) | `ta – ngươi` / `con mồi` (gầm gừ, dữ tợn) | Không lễ nghi xã giao loài người; giọng thô mộc, mạnh mẽ. |
| **Eb** (Nữ) | Pháp sư Thủy Triều (Tidecaster) — từng chống Kyros, sắc bén, bất phục | `tôi – anh` (Nam) / `tôi – cô` (Nữ) hoặc `tôi – cậu` khi đã tin tưởng | `tôi – kẻ tay sai` / `tao – mày` (khi phẫn nộ cực điểm) | Phân biệt rõ giọng châm biếm ban đầu với sự tin cậy về sau. |
| **Sirin** (Nữ, thiếu niên) | Archon of Song — trẻ tuổi nhưng từng trải, đa nghi, mỉa mai | `tôi – anh` (Nam) / `tôi – chị` hoặc `tôi – cô` (Nữ) đầy mỉa mai; lên giọng quyền uy Archon thì dùng `ta – ngươi` | `ta – ngươi` / `tao – mày` | Giữ sự tương phản giữa tuổi trẻ và quyền năng đáng sợ của một Archon. |
| **Tunon the Adjudicator** (Nam) | Archon of Justice — cấp trên trực tiếp của Fatebinder | `ta – ngươi` (quyền uy tuyệt đối của Chấp Chính Pháp Luật với thuộc cấp) | `ta – ngươi` (lạnh lẽo, tuyên án) | Tuyệt đối không dùng `mày/tao` chợ búa; luôn giữ uy nghiêm pháp đình. |
| **Graven Ashe** (Nam) | Archon of War — lão tướng Disfavored, coi quân như con | `ta – ngươi` (uy nghiêm bậc bề trên) hoặc `ta – Định Mệnh Sứ` (trân trọng) | `ta – ngươi` (nổi giận uy mãnh) | Giọng trầm hùng, nặng tình đồng đội và danh dự phương Bắc. |
| **The Voices of Nerat** (Nam / đa nhân cách) | Archon of Secrets — điên loạn, xảo quyệt, đa giọng | `ta / chúng ta – ngươi` (biến ảo giữa ngọt ngào rợn người và điên cuồng) | `ta / chúng ta – ngươi` (đe dọa thiêu sống/nuốt tâm trí) | Giữ nét lúc xưng `ta`, lúc xưng `chúng ta` khi các tâm trí trong đầu hắn đồng thanh. |
| **Bleden Mark** (Nam) | Archon of Shadows — sát thủ lạnh lùng của Kyros | `ta – ngươi` hoặc `tôi – cậu/cô` (kiệm lời, lạnh tanh, ẩn ý đe dọa) | `ta – ngươi` (ngắn gọn, chết chóc) | Cực kỳ tiết kiệm chữ; tránh dịch rườm rà. |
| **Lính / Dân thường The Tiers** | Nhiều tầng lớp | Lính dưới quyền: `tôi – ngài / thưa ngài` (Nam) · `thưa bà / thưa ngài` (Nữ). Dân sợ hãi: `tôi – ngài / Định Mệnh Sứ`. Quân nổi dậy: `ta – ngươi` / `tôi – anh/cô`. | `tao – mày` / `ta – ngươi` | Phản ánh rõ địa vị thống trị của Fatebinder trong đế chế Kyros. |

---

## 6. Worker Translation & QA Checklist (For `/swarm` Step 4 — EN)

1. Read the entire conversation chain (`FromNodeID → ToNodeID`) and inspect `speaker_name`, `speaker_mood`, `comments`, `scene_location`, `hostility_flip`, and `gendered_hint_langs` BEFORE translating node 1.
2. Match `Thu_vien_thuat_ngu_AI.json` 100% for both `vi100` and `vi50`. Never invent divergent translations for locked terms.
3. Keep all `[url=glossary:...]`, `[url=lore:...]`, `[Player Name]`, `[Player Title]`, `[Plainsgate]`, `[Power]`, `{0}`..`{7}`, and `\n` tags 100% intact; use straight ASCII `"` for spoken quotes.
4. Populate `vi100_female` / `vi50_female` whenever EN `FemaleText` differs OR Vietnamese phrasing addresses/refers to the Fatebinder with a gendered pronoun/title.
5. Verify character ratio (`~1.05×–1.13×` EN in dialogue), zero banned MT clichés, zero wuxia clichés, zero bilingual tautologies in `vi50`, and zero `(English)` glosses in `vi100`.
6. If any term in `Thu_vien_thuat_ngu_AI.json` does not fit its real in-game context, **do not edit the JSON** — submit a `GLOSSARY_ESCALATION` note to the Queen (`Neon Extra High`) for approval and global sync.
