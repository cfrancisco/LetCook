# 🍳 Let’s Cook

**A Serious Game Protocol for Controlled Emotional Induction**

## Overview

**Let’s Cook** is a serious game developed in 2023 as part of an experimental protocol designed for **controlled emotional induction in a laboratory setting** (CAAE: 67799523.9.0000.5407).

The project aims to systematically manipulate emotional states through structured interaction with AI-controlled agents in a time-pressured cooking simulation environment.

---

## Experimental Rationale

Digital games provide a structured, controllable environment capable of eliciting measurable emotional responses. Let’s Cook was designed to:

* Provide high experimental control
* Enable behavioral standardization
* Manipulate social interaction variables
* Induce distinct affective states under time pressure

The emotional manipulation is operationalized through controlled variation in the behavior of an AI assistant interacting with the participant.

---

## Game Design

The game was developed using **Unity 2021 LTS**, incorporating open-source and freely available assets.

Participants assume the role of a cook responsible for preparing and delivering as many orders as possible within **60 seconds per round**.

### Core Mechanics

* Cooperative interaction between:

  * The player (participant-controlled cook)
  * A virtual assistant (AI-controlled agent)
* Order generation and scoring system
* Continuous on-screen display of:

  * Remaining time
  * Current score
  * Pending orders
* Performance evaluation system (0–3 stars per round)

---

## Virtual Environment

The kitchen simulation includes:

**Workstations**

* Cutting board
* Stove
* Assembly counter
* Delivery area

**Ingredients**

* Tomato
* Onion

**Recipes**

* Tomato + Tomato
* Onion + Onion

Additional features:

* Dialogue box displaying assistant emojis
* Auditory alerts (burning food, new orders, time expiration)

---

## Experimental Manipulation: Assistant Personality Profiles

The primary independent variable consists of three AI behavioral profiles designed to elicit distinct emotional responses.

### 1. Facilitator (Positive Induction Condition)

Designed to elicit positive affect (e.g., satisfaction, confidence, enjoyment).

Behavioral parameters:

* Increased movement speed
* Efficient chopping and delivery
* Cooperative task prioritization
* Positive emoji feedback

---

### 2. Neutral (Control Condition)

Designed to minimize emotional interference.

Behavioral parameters:

* Baseline movement speed
* Neutral emoji feedback
* No cooperative enhancement or sabotage

---

### 3. Detractor (Negative Induction Condition)

Designed to elicit negative affect (e.g., frustration, stress, irritation).

Behavioral parameters:

* Reduced movement speed
* Occasional failure to prioritize tasks
* Delayed responses
* Sarcastic, confused, or sleepy emoji feedback
* Subtle task interference behaviors

---

## Session Configuration

Number of phases, time or score that ends each phase, speeds, orders, expiration, points and the
values of each assistant (speed, chance of sleeping, chopping time, face) are in
`Assets/Resources/protocol-default.json`. The fields and rules are described in
[`contracts/protocol.md`](specs/001-config-geral-pesquisa/contracts/protocol.md).

* A link can open the game with another configuration, without a new build:
  `https://cfrancisco.github.io/LetCook/?config=configuracao-exemplo-1`. Researchers make
  and publish them in [this page](https://cfrancisco.github.io/letscook-configuracoes/), and the
  results server (`server/`) keeps them.
* The start screen shows the name of the configuration in the link, so give it a neutral name.
* To try a configuration, add `&teste=1` to its link. The start screen then has **Iniciar fase
  aleatória**, which goes straight to one of its phases with a random helper. The link of the
  participants does not have this button; the game without any configuration does.
* `?config=rascunho` opens what a researcher is editing in that page and has not published, left in
  the browser by its button **Testar antes de publicar**. It works only in that browser.
* The game reads the configuration when it opens. If anything is invalid, or the one in the link
  can't be loaded, it says what is wrong and does not start.
* Each session also writes `*_config.json` next to `*_levels.csv`, with the configuration and the
  values used in each phase played.
* Files that start with `teste_` come from **Iniciar fase aleatória**, from a link with `teste=1` or
  from a draft. Files that start with `incompleta_` come from a session the person left with **Sair**
  before the end.

## Display and Self-Report Data

**Screen proportion.** The WebGL build always runs at **16:9**. The page template
(`Assets/WebGLTemplates/LetsCook16x9`) sizes the canvas to the largest 16:9 box that fits the
window or the screen, with black bars on the sides, including in fullscreen.

**EmojiGrid values** (`EmojiGrid After Round(X)` / `EmojiGrid After Round(Y)` in `*_levels.csv`):

* Range **-50 to 50** on each axis, relative to the grid's own clickable area:
  `0` is the center, `-50` the left/bottom edge, `50` the right/top edge.
* The value does not depend on the screen resolution: the mouse is converted to the
  1920x1080 design space in which the grid area was measured (`DesignSpaceInput.cs`).
* `NA` means there was no click on the grid. Now the round can only be sent after a click, so `NA`
  appears only in older results.
* Results recorded before this change used `-141` (X) and `-83` (Y) for "no click", and could
  repeat the previous round's answer when the grid was not clicked.

The SAM scales (`Arousal`, `Valence`) use the same design-space conversion; their 1-9 values
are unchanged, and `-1` still means "no click".

## CI/CD

* **CI** (`.github/workflows/ci.yml`): every pull request runs the Edit Mode tests in Unity
  (GameCI), and the results show up as a check on the PR.
* **CD** (`.github/workflows/cd.yml`): every push to `master` runs the tests and the WebGL build
  side by side. Only when both succeed, and only from `master`, the build is published to GitHub
  Pages (repository variable `PAGES_VIA_ACTIONS` set to `true`). A newer push cancels a build still
  running, and a push that only touches docs or specs starts no build.
  The old `/BuildWeb/` address redirects to the new build.
* **Game version**: the corner of the start screen shows it. Every CD build gets its own number,
  the number of the workflow run: `v0.4.1.18` is build 18, and a higher last number is a newer
  build. `v0.4.1.18-teste` was built from another branch. `v0.4.1-dev` is the Editor or a build
  made on someone's computer, which has no number of its own. To change the `0.4.1` part, edit
  Player Settings > Version and keep the `-dev` ending.
* Both need the repository secrets `UNITY_EMAIL` and `UNITY_PASSWORD` (Unity Personal license,
  activated with the Unity account on each run).
* The Unity version comes from `ProjectSettings/ProjectVersion.txt`. Packages referenced by a path
  on someone's own computer (`file:C:/...` in `Packages/manifest.json`) cannot be found in CI.
* Only `master` saves the Unity `Library` cache; pull requests just read it. This keeps the caches
  under GitHub's 10 GB limit, so builds don't have to import every asset again.
* **AI review** (`.github/workflows/revisao-ia.yml`): Claude reviews every pull request opened
  from a branch of this repository and comments on it. Needs the Claude GitHub App installed and
  the repository secret `CLAUDE_CODE_OAUTH_TOKEN` (from `claude setup-token`).
* **Dependabot** (`.github/dependabot.yml`): opens one pull request a week when the actions used
  by the workflows have new versions. Unity packages are not covered (Dependabot doesn't support
  the Unity Package Manager). For CI to run on its pull requests, `UNITY_EMAIL` and
  `UNITY_PASSWORD` must also be saved as Dependabot secrets.

---

# 🔥 Undercooked

**Technical Predecessor Project**

## Overview

**Undercooked** is a fan-made technical recreation inspired by **Overcooked**, developed as a programming and game architecture exercise.

This project:

* Has no commercial intent
* Has no legal affiliation with the original franchise
* Was created as a technical learning and production challenge
* Focused on system implementation rather than game design innovation

Undercooked served as the foundational technical prototype that later informed the architecture of Let’s Cook.

---

## Design Goals

* Recreate core cooking-game mechanics
* Implement a complete and functional gameplay loop
* Maintain reduced scope (single-level implementation)
* Emphasize code architecture and systems design

---

## Core Implemented Systems

* Context-based `Interactable` selection (proximity + orientation)
* `IPickable` interface abstraction
* Contextual Pick/Drop logic
* Ingredient sourcing from crates
* Chopping system
* Cooking system with timers and burn states
* Plate assembly and validation
* Dual-avatar control switching
* Trash and sink systems
* Animated order panel UI

Player movement and interaction timing were carefully recreated to approximate the responsiveness and pacing of the reference title.

---

## Technical Highlights

* Asynchronous programming combined with Coroutines
* Extensive use of C# Pattern Matching
* Event-based Unity Input System
* Particle Systems (smoke, steam, dust, stars)
* Custom Unity Package usage
* Shader Graph materials

---

## Development Tools

* Unity 2021.3.11f1 LTS
* Autodesk Maya
* Adobe Photoshop
* Adobe Illustrator

Auxiliary tools:

* Unity Cinemachine
* LeanGUI
* LeanTransition
* FBX Exporter

---

## Relationship Between Projects

Undercooked functioned as a technical sandbox for:

* Interaction architecture
* State management systems
* Gameplay loop refinement

Let’s Cook extends that foundation into a scientifically structured serious game framework designed for experimental research.