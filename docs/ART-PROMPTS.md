# 클로드로 “재밌는 게임 만들어줘” 해서 만든 겜 · 그림 제작 기록

2026년 12월 31일 기준, 내장 OpenAI ImageGen으로 생성했다. 외부 게임 이미지나 음악은 가져오지 않았다. 전투 중 실루엣과 효과의 우선순위는 [Riot Games의 가독성 설계 글](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/)을 참고했다.

## 적용 방식

- 원화와 한글 로고는 `GameUi`가 각각 화면과 메뉴에 맞춰 배치한다. 한글 제목에는 Windows 파일명으로 사용할 수 있는 둥근따옴표를 쓴다.
- `Sanctuaries`는 위에서 아래로, 왼쪽에서 오른쪽으로 읽는다. 정원·사막·호수, 종탑·숲·왕좌 순이다. `IslandBuilder.FloorMaterial`에서 챕터와 영역을 연결하고 `DawnToon.shader`가 바닥에 투영한다. 이전 그림 `Pavements`는 원본으로 보관한다.
- `Sigils`의 앞 15칸은 `UpgradeKind` 순서다. 마지막 칸은 일시 정지 화면의 주인공이다. `UiKit.Tile`이 원본 비율을 기준으로 자른다.
- 모든 그림은 Unity에서 원본 가로세로 비율을 유지한다. 로고에는 투명도 처리를 적용했다.

## 최종 이미지 경로와 생성 프롬프트

### `Assets/_Game/Resources/DawnArt/Daybreak.png`

```text
Original high-end fantasy action RPG painted title background art, 16:9 2048x1152 landscape full bleed, NO text NO UI NO typography. Gorgeous atmospheric storybook gouache, crisp expressive anime graphic shapes, carved edges, lavish hand-painted fantasy environment, stars and windswept golden embers. Compose specifically for a game title. Entire LEFT 40 percent deep midnight indigo NEGATIVE SPACE of shadowed airy layered ruins and foliage and stars, quiet, dark and low detail, no bright lights there. On the RIGHT at x=70%, large iconic full-body heroic small wandering sword guardian, 3/4 profile looking left, standing on the edge of an overgrown broken stone sky platform dotted with little moonflowers and gold wild grasses. Head at y=31%, boots at y=78%. Huge pointed ivory hood with gold border folded back, face a featureless inky shadow with two tiny vertical glowing gold eyes, bright amber-orange long scarf fluttering far towards right like two flame ribbons, ornate short scalloped ivory cloak with gold embroideries over indigo armor, dark boots and gloves. In one hand holds a long slender luminous pale golden sword pointing down-left. Strong striking silhouette. Behind the figure a breathtaking huge luminous pale ivory full moon in deep ultramarine and cyan predawn sky, broken soaring gothic arches framing moon, distant floating islands with tall ruined spires and trailing waterfalls over a sea of painterly layered turquoise clouds, narrow apricot glow on horizon. Romantic melancholy, sense of adventure and hope. Bold tonal contrast, lots of exquisite painterly detail with sharp confident strokes especially character. No other people, no logo, no lettering, no watermark.
```

### `Assets/_Game/Resources/DawnArt/Sigils.png`

```text
Square image, a perfectly aligned 4 columns x 4 rows GAME ICON SPRITE SHEET, 16 equally spaced illustrated magic spell icons, 4 across and 4 down. NO frames NO gridlines NO text or UI, solid deep ink navy (#081025) background across entire page. Every icon fits comfortably inside its own square with 12 percent free dark margin, centered exactly. Spectacular stylized high contrast hand painted cel shaded fantasy grimoire game icons, crisp bold shapes, luminous highlights, sharp sweeping motion trails and little sparks, cohesive midnight blues and golden edges. Each is an iconic distinct object readable small. Strict order left to right. ROW ONE: orange falling burning meteor with long fiery tail; icy blue sharp six pointed snowflake flower; branching periwinkle-blue chain lightning between three small nodes; purple cosmic black hole vortex. ROW TWO: radiant golden crescent moon slash; single pale violet thunderbolt striking ground; glowing orange fireball with leaping sparks; double ghostly cyan silhouette of dashing hooded warrior. ROW THREE: mint green whirling wind slashes; three small golden flames orbiting a dark center; three bright ivory golden swords flying upwards; ornate ivory and gold winged kite shield. ROW FOUR: orange volcanic inferno erupting from burning ground; explosion of blue ice crystal shards; a silver sword wreathed in purple lightning; a white hood with gold trim, dark face, two glowing amber eyes and orange scarf, portrait. Exactly 16 individual clean icons, never overlapping. No words, no letters.
```

### `Assets/_Game/Resources/DawnArt/Pavements.png`

```text
Generate a 3 columns x 2 rows perfectly regular texture atlas, landscape 3:2, high resolution. SIX equal SQUARE texture samples touching edge to edge, NO margins, NO borders, NO dividers. Each square is a different hand painted fantasy action game ground material seen STRICTLY STRAIGHT DOWN, orthographic top view. Flat seamless floor covering every pixel, no horizon, no cliff, no objects, NO perspective, NO shadows cast from outside, no UI, NO characters NO text. Premium stylized hand painted gouache fantasy game floor textures. Restrained values, moody midtone surfaces, subtle wear, pleasing variation in scale, highly artistic confident chiseled brushwork. All six are large open areas of calm uninterrupted walkable floor from ancient sky temples. A delicate, worn ornamental circular mandala motif unique to each floor inlaid into each surface at its center, very subdued, low contrast, roughly half of square width. The corners and edges can be a little busier, center must be very quiet for battle gameplay. TOP LEFT blue slate garden paving stones in irregular flagstones, fine moss between stones, scattered tiny teal leaves, subtle engraved lotus rosette. TOP MIDDLE honey ochre warm sandstone slabs half buried in beautifully rippled golden desert sand, ancient golden sun carving. TOP RIGHT cracked blue glacial frozen lake translucent layered glacial fissures, white frost at edges and etched snowflake. BOTTOM LEFT haunted purple twilight gothic bell tower, violet cobbles with old brass clockwork dial inlaid. BOTTOM MIDDLE emerald woodland green flagstones covered by mossy grass, winding roots at edges, scattered yellow leaves and carved ancient tree knot. BOTTOM RIGHT dark wine colored shattered obsidian marble, antique tarnished gold intricate solar eclipse rays, no glowing lava. All floor materials edge to edge. 3 panels across, two down, perfectly square separate images.
```

### `Assets/_Game/Resources/DawnArt/Wordmark.png`

```text
Premium Korean fantasy video game logo, custom hand-painted Korean calligraphy in three stacked lines, transparent cutout background. Text must be perfect and EXACT, including both quotation marks on the second line. Text reads:
클로드로
"재밌는 게임 만들어줘"
해서 만든 겜

Every Hangul letter must be clear and spelled accurately. First line is small graceful champagne gold lettering, centered, flanked by two thin ornate gold filigree lines with tiny four-pointed stars. Second line is the hero, very large and boldly legible, dynamic warm ivory brush strokes with tapered ink accents, clear spaces between words, one single line including opening and closing quotation marks. Third line is centered, medium sized warm ivory calligraphy, same style. Horizontal wide overall 2:1 composition. Strong legible ivory-white Korean strokes with soft delicate gilding on the stroke ends. Must stand out over a dark midnight blue sky background in the game. Absolutely no dark background, no red stamp, no other words, no frames or Latin or Chinese, no mockup. Only the precise three lines of Korean type and fine gold flourishes floating on transparent canvas. All strokes contained comfortably in frame.
```

## 2027년 1월 1일 추가 원화

내장 OpenAI ImageGen으로 제작한 게임 전용 그림이다.

### `Assets/_Game/Resources/DawnArt/Sanctuaries.png`

정사영 바닥 6종을 3열 2행으로 배치했다. 연꽃 정원, 금빛 풍뎅이 문양의 사막, 빙하 호수, 황동 시계탑, 고목의 나선과 버섯 숲, 월식의 검 순이다. 중앙은 차분하게 두고 바깥에 세부 묘사를 모았다.

### `Assets/_Game/Resources/DawnArt/Sovereigns.png`

같은 순서로 그린 보스 등장 화면과 체력 막대용 초상화다. 사슴뿔 해골, 양뿔 파라오, 얼음 왕관, 청동 종 투구, 등불 망령, 월식의 마왕을 그렸다. `SovereignArmor`가 대응하는 투구와 갑옷을 3D 메시로 만든다.

### `Assets/_Game/Resources/DawnArt/Sigils2.png` (새 능력 아이콘 16개)

새 능력은 `UiKit.SecondTile`이 이 도판에서 자른다. `SigilPainter`는 파일이 누락될 때와, 도판에 칸이 없는 큰 검과 벼린 날에 쓰인다.
정사각형(1254×1254 이상), 4×4칸, 칸 사이 선 없음. 칸 순서는 `UpgradeKind`의 `Ray`부터와 같다.

| | 1열 | 2열 | 3열 | 4열 |
|---|---|---|---|---|
| 1줄 | 새벽 광선 | 회오리 검 | 별의 낙인 | 되받아치기 |
| 2줄 | 달빛 반격 | 불꽃 발자국 | 두 번째 새벽 | 한낮 |
| 3줄 | 땅에 뜬 해 | 꺼지지 않는 불씨 | 별 부스러기 | 겹친 주문 |
| 4줄 | 마지막 숨 | 변덕쟁이 별 | 검의 폭풍 | 초신성 |

```text
Square image, a perfectly aligned 4 columns x 4 rows GAME ICON SPRITE SHEET, 16 equally spaced illustrated magic icons, 4 across and 4 down. NO frames NO gridlines NO text or UI, solid deep ink navy (#081025) background across entire page. Every icon fits comfortably inside its own square with 12 percent free dark margin, centered exactly. Spectacular stylized high contrast hand painted cel shaded fantasy grimoire game icons, crisp bold shapes, luminous highlights, sharp sweeping motion trails and little sparks, cohesive midnight blues and golden edges. Each is an iconic distinct object readable small. Strict order left to right. ROW ONE: thick diagonal golden-white light beam bursting out of a glowing orb; ivory sword surrounded by two spinning circular golden slash trails; bright pink four-pointed star brand inside a thin glowing ring; ivory sword edge deflecting a pink energy orb back as a golden arrow of light. ROW TWO: pale blue crescent moon with eight blue light shards bursting outward; three burning orange footprints in a rising diagonal line; two overlapping suns rising over a dark horizon, one golden and one ghostly blue; blazing noon sun with a golden sword blade in its center. ROW THREE: small golden sun hovering above a scorched glowing ring on the ground; orange phoenix rising with wings spread from one ember; three glittering golden stars with a trail of star dust; two overlapping violet magic circles with a white star where they cross. ROW FOUR: cracked pink glowing heart-like orb splitting in half; mischievous rainbow-tinted star with orbiting fire, ice, lightning and light sparks; golden sword inside a storm of six flying crescent blades; golden star exploding as a supernova with shockwave rings and flying star fragments. Exactly 16 individual clean icons, never overlapping. No words, no letters.
```
