# PlannerPro — Micro SCRUB Prompts

**Repo:** https://github.com/architect4hire/plannerpro
**Pattern:** Context → Plan → Execute (layered) → Verify, with every prompt in full [S][C][R][U][B] form.
**Doctrine:** Each prompt is small enough to fit in a paragraph. Each layer produces less than ~200 lines. Each layer constrains the next. Restrictions are tiered CRITICAL / IMPORTANT / PREFERRED. Fix the plan, not the code.

**Mode legend:**

- **Chat** = Claude Code Chat (reasoning, naming, contracts, verification)
- **Agent** = Copilot Agent Mode (multi-file generation with build verification)
- **Edit** = Claude Code Edit Mode (surgical, B-dominant changes)

---

## The Domain, In One Paragraph

One delivery team. Three concurrent, independent projects. One board. Columns are workflow states (Backlog → Ready → In Progress → Review → Done). Swimlanes are projects. The rule that makes this tool worth building: **work-in-progress limits belong to the person, not the project.** A team member's WIP limit applies across all three projects simultaneously — the exact thing no per-project board can see.

---

## Phase 0 — Getting Off the Ground

### Prompt 0.1 — Solution Scaffold

**Mode: Agent** (multi-file, runs builds to verify)

```
[S] Scaffold the PlannerPro solution in the current empty repo:
    - PlannerPro.sln at the root
    - src/PlannerPro.Api — ASP.NET Core 10 Web API project
    - tests/PlannerPro.Tests — xUnit test project referencing the Api project
    - plannerpro-ui — Angular 20 standalone workspace (npx @angular/cli),
      with @angular/cdk installed for drag-drop
    - .editorconfig at the root (4-space C#, 2-space TS, file-scoped
      namespaces enforced)
    - README.md stub: project name, one-line description, build/run
      commands for both api and ui
    Run dotnet build and ng build to confirm both compile.

[C] .NET 10 SDK, EF Core 10, Angular 20 with standalone components and
    signals. Angular workspace created with routing=false, style=css,
    ssr=false.

[R] CRITICAL — Do NOT:
    1. Add any domain code, entities, or controllers — this prompt is
       scaffolding only. Domain work starts in Layer 1.
    2. Replace or modify the existing .gitignore or LICENSE — they are
       already correct.
    IMPORTANT — Do NOT:
    3. Add Docker, Aspire, or CI files — deployment is a later decision,
       not a day-one decision.
    4. Add NuGet packages beyond EF Core 10 (SqlServer provider) and
       Swashbuckle.

[U] Solo-architect POC for a client engagement. Will be a public
    reference repo, so the scaffold should look like the first commit of
    a real project, not a tutorial.

[B] N/A — empty repo.
```

**Review gate:** both builds green, tree matches the structure above, nothing else exists.

---

### Prompt 0.2 — Custom Instruction Files (Pre-load C, R, U)

**Mode: Chat** (this is a writing task, not a generation task)

```
[S] Create two custom-instruction files at the repo root:
    - CLAUDE.md
    - .github/copilot-instructions.md
    Both must encode, as standing rules: the tech stack (from Prompt 0.1),
    the architecture (Controller → Facade → BusinessManager → DataManager
    → DbContext; interfaces beside implementations; DI in Program.cs),
    naming conventions (*Facade, *BusinessManager, *DataManager,
    *MappingExtensions, *ViewModel suffixes; Domain/, Data/, Business/,
    Controllers/, Dtos/ folders inside PlannerPro.Api), audit fields on
    every entity (CreatedBy/On, UpdatedBy/On), soft delete via IsDeleted,
    hand-rolled mapping only, decimal-never-double on any numeric that
    could become money, and signals-not-RxJS-subjects for Angular
    component state.

[C] CLAUDE.md additionally gets an "Edit Mode Guidance" section:
    do not change public signatures, existing tests must pass, method
    ordering preserved. copilot-instructions.md additionally gets an
    "Agent Mode" section: stay inside the directories named in the
    prompt, run dotnet build after generation, report failures rather
    than silently retrying.

[R] CRITICAL — Do NOT:
    1. Include any business rules about WIP limits or status transitions
       in these files — those are per-prompt decisions that must stay
       visible in the prompts, not buried in standing instructions.
    IMPORTANT — Do NOT:
    2. Exceed ~60 lines per file. Standing instructions that nobody
       reads are standing instructions that nobody maintains.

[U] These files make every subsequent prompt in this document shorter —
    C and most of R are pre-loaded from here on.

[B] N/A — new files.
```

**Review gate:** read both files end-to-end once. Everything in them applies to *every* future prompt, so errors here compound.

---

## Chain Step 1 — Context

The repo is greenfield, so context comes from the domain brief rather than existing code. The point of this step is unchanged: make the AI demonstrate understanding *before* it produces anything, and correct misunderstandings while they cost one sentence to fix.

### Prompt 1.1 — Domain Context

**Mode: Chat**

```
Read CLAUDE.md first. Then read this domain brief:

PlannerPro tracks three independent projects for ONE delivery team on
ONE board. Board columns are workflow states: Backlog, Ready,
InProgress, Review, Done. Swimlanes are projects. Work items belong to
exactly one project and optionally one assignee. Team members have a
personal WIP limit (default 3) that applies to their InProgress items
ACROSS ALL PROJECTS — this cross-project view is the entire reason the
tool exists. Status moves one step forward or one step backward, never
skipping. Work items are soft-deleted. Every write is audited.

[S] Summarize back, in prose: (1) the entities you believe exist and
    their key relationships, (2) where the WIP rule must be enforced and
    why, (3) which status transitions are legal from each state,
    (4) what the board read model looks like as a single payload.

[R] CRITICAL — Do NOT:
    1. Generate any code in this step.
    2. Invent entities or fields not implied by the brief — flag open
       questions instead of resolving them silently.

[U] This summary is the checkpoint before Plan. Errors caught here cost
    one correcting sentence; errors caught in Layer 3 cost a rebuild.

[B] N/A.
```

**Review gate:** the summary must say the WIP rule is enforced in the business layer server-side and is scoped to the person, not the project. If it says anything else, correct it in prose now.

---

## Chain Step 2 — Plan

### Prompt 2.1 — Backend Plan

**Mode: Chat** (same session as Context)

```
[S] Propose, in prose only, the backend plan for PlannerPro.Api:
    - The entity set with properties (Project, WorkItem, TeamMember)
    - The enums (WorkItemStatus, Priority) with exact members
    - The interface contracts: IBoardFacade (read), IWorkItemFacade
      (write), and their BusinessManager/DataManager counterparts
    - The endpoint list with verbs and routes
    - Exactly where the WIP check and the transition check live, and
      what exception or result type an illegal move returns
    - The board read model shape (one GET, one payload, items grouped
      for direct rendering)

[R] CRITICAL — Do NOT:
    1. Generate code.
    2. Put the WIP check or transition check anywhere except the
       BusinessManager — not the controller, not the DataManager, not
       the client.
    IMPORTANT — Do NOT:
    3. Propose more than the three aggregates. No sprints, no epics, no
       comments, no attachments — v1 is the board and the WIP rule.

[U] I will edit this plan in prose before any Execute prompt runs. The
    plan, once agreed, is the [C] block for every backend layer below.

[B] N/A.
```

**Review gate:** this is where you argue. Push on naming (Layer 1 names propagate everywhere), push on the board payload shape (the Angular component renders it directly — no client-side regrouping), and confirm the move endpoint carries both the target status and a sort order. Fix the plan, not the code.

---

## Chain Step 3 — Execute: Backend, Four Layers

Each layer is one prompt, one review, one commit. Layer boundaries follow the contract → data → business → HTTP ordering; naming decisions live in Layer 1 because they are cheap there and expensive everywhere else.

### Prompt 3.1 — Layer 1: Contracts and Shape

**Mode: Chat** (naming matters most here; discuss before accepting)

```
[S] Create the PlannerPro contract layer per the agreed plan:
    - WorkItemStatus enum: Backlog, Ready, InProgress, Review, Done
    - Priority enum: Low, Medium, High, Critical
    - Domain entity skeletons (properties only): Project, WorkItem,
      TeamMember — all with audit fields and IsDeleted
    - IBoardFacade: GetBoardAsync(ct)
    - IWorkItemFacade: CreateAsync, UpdateAsync, MoveAsync(id, toStatus,
      sortOrder, ct), AssignAsync(id, memberId, ct), ArchiveAsync(id, ct)
    - View model shapes: BoardViewModel, ProjectLaneViewModel,
      WorkItemViewModel, TeamMemberViewModel (properties only)

[C] Per CLAUDE.md conventions. Files land in Domain/, Dtos/, and the
    interface files beside their future implementations.

[R] CRITICAL — Do NOT:
    1. Implement any method bodies — signatures only.
    2. Add EF Core attributes to entities — configuration is fluent and
       happens in Layer 2.
    IMPORTANT — Do NOT:
    3. Add methods beyond the ones listed. If a method feels missing,
       say so in prose instead of adding it.

[U] Every subsequent layer references these names. This is the layer
    that gets the disproportionate review.

[B] N/A.
```

**Review gate:** ~60–80 lines. Read all of it. Rename anything you don't love *now*.

---

### Prompt 3.2 — Layer 2: Data and Mapping

**Mode: Agent** (multi-file, mechanical, build-verified)

```
[S] Implement the PlannerPro data layer:
    - PlannerProDbContext: fluent configuration for all three entities,
      global query filter on IsDeleted, index on
      (WorkItem.ProjectId, WorkItem.Status, WorkItem.SortOrder)
    - IWorkItemDataManager + WorkItemDataManager,
      IProjectDataManager + ProjectDataManager,
      ITeamMemberDataManager + TeamMemberDataManager —
      CRUD with AsNoTracking on all reads, plus
      CountInProgressForMemberAsync(memberId, ct) on the work item
      data manager (counts across ALL projects)
    - WorkItemMappingExtensions: ToDomain, ToViewModel, ApplyUpdate
    - Seed data: three projects (distinct ColorKey values), five team
      members (WipLimit 3), ~20 work items spread across projects and
      statuses

[C] Reference Layer 1 contracts — do not redefine them. EF Core 10,
    SQL Server provider, migrations in Data/Migrations.

[R] CRITICAL — Do NOT:
    1. Put any business logic (transition rules, WIP checks) in a
       DataManager — Layer 3 owns rules; this layer moves data.
    2. Filter CountInProgressForMemberAsync by project — the count is
       cross-project by definition. This is the query the whole tool
       exists to answer.
    IMPORTANT — Do NOT:
    3. Use AutoMapper or reflection mapping — hand-rolled extensions
       only.
    4. Expose IQueryable outside a DataManager.

[U] Same as Layers above; the seed data must make the board demo-able
    on first run.

[B] N/A — extends Layer 1.
```

**Review gate:** mapping bugs are the most common failure at this layer. Diff `ToViewModel` against the Layer 1 shapes field by field.

---

### Prompt 3.3 — Layer 3: Business Rules

**Mode: Chat** (the rules are subtle; this is money-adjacent-grade care)

```
[S] Implement the PlannerPro business layer:
    - IWorkItemBusinessManager + WorkItemBusinessManager
    - IBoardBusinessManager + BoardBusinessManager
    - WorkItemFacade and BoardFacade (thin — delegate to their
      BusinessManagers only)
    - Transition rule: a move is legal only to the immediately adjacent
      status (one step forward or one step backward in the Backlog →
      Ready → InProgress → Review → Done order). Illegal moves throw
      InvalidOperationException with the from/to states in the message.
    - WIP rule: a move INTO InProgress, or an assignment of a member to
      an item already InProgress, must call
      CountInProgressForMemberAsync; if the count is already at the
      member's WipLimit, throw a WipLimitExceededException carrying the
      member name, limit, and current count.
    - Moving an unassigned item into InProgress is allowed (no member,
      no WIP check).

[C] Reference Layer 2 data managers for all data access. No DbContext
    in any BusinessManager or Facade.

[R] CRITICAL — Do NOT:
    1. Enforce the WIP rule per project — the limit is per PERSON,
       across all projects. If this rule is project-scoped, the product
       is pointless.
    2. Allow status skips in any code path, including Create — new
       items are Backlog, no exceptions.
    IMPORTANT — Do NOT:
    3. Let a Facade bypass its BusinessManager.
    4. Swallow the WIP exception anywhere in this layer — it must
       surface to the controller.

[U] These two rules ARE the product. Everything else in the repo is
    scaffolding around them.

[B] N/A — extends Layers 1–2.
```

**Review gate:** trace both rules by hand. Then write down, in the prompts doc, any case you're deferring (e.g., re-ordering within a column doesn't touch the rules) so the deferral is deliberate.

---

### Prompt 3.4 — Layer 4: HTTP Surface and Wiring

**Mode: Agent**

```
[S] Implement the PlannerPro HTTP layer:
    - BoardController: GET /api/board → BoardViewModel (200)
    - WorkItemsController: POST /api/workitems (201),
      PUT /api/workitems/{id} (204), PATCH /api/workitems/{id}/move
      (204), PATCH /api/workitems/{id}/assign (204),
      DELETE /api/workitems/{id} (soft archive, 204)
    - WipLimitExceededException maps to 409 Conflict with a problem
      details body containing member, limit, and current count
    - InvalidOperationException from transitions maps to 422
    - Program.cs: full DI registration (Scoped throughout), DbContext,
      OpenAPI, CORS for the Angular dev origin

[C] Controllers inject Facades only — no BusinessManager, DataManager,
    or DbContext anywhere in a controller. [ApiController] attribute,
    route conventions as listed.

[R] CRITICAL — Do NOT:
    1. Catch the WIP or transition exceptions inside action methods —
       map them once, centrally, in an exception-handling middleware or
       filter.
    IMPORTANT — Do NOT:
    2. Add endpoints beyond the six listed.
    3. Return entity types from any action — ViewModels only.

[U] The 409 body is rendered verbatim by the UI toast in frontend
    Layer 5 — its shape is a contract, not a detail.

[B] N/A.
```

**Review gate:** hit all six endpoints from the OpenAPI page; deliberately trigger the 409 and the 422 and read the bodies.

---

### Prompt 3.5 — Layer 5: Tests

**Mode: Agent** (creates files, runs them, fixes compilation)

```
[S] Generate unit tests for WorkItemBusinessManager covering:
    - Legal one-step forward and one-step backward moves succeed
    - A two-step skip (Backlog → InProgress) throws
    - Move into InProgress at exactly the WIP limit throws
      WipLimitExceededException
    - Move into InProgress one under the limit succeeds
    - The WIP count is verified as CROSS-PROJECT: arrange the member's
      existing InProgress items across two different projects and
      assert the move of a third project's item is blocked
    - Unassigned item into InProgress performs no WIP check

[C] xUnit + Moq + FluentAssertions. Arrange/Act/Assert with regions.
    Mock the data managers. File: tests/PlannerPro.Tests/Business/
    WorkItemBusinessManagerTests.cs.

[R] CRITICAL — Do NOT:
    1. Test through the controller or the DbContext — this suite pins
       the business layer in isolation.
    2. Weaken any assertion to make a test pass — if a test fails, stop
       and report; the code or the rule is wrong, not the test.
    IMPORTANT — Do NOT:
    3. Invent additional business rules to test — six cases, as listed.

[U] The cross-project case is the regression guard for the product's
    reason to exist. It is the one test that must never be deleted.

[B] All existing code compiles unchanged — tests only.
```

---

## Chain Step 4 — Verify: Backend

### Prompt 4.1 — Backend Verify

**Mode: Chat**

```
[S] Re-read the completed PlannerPro.Api project and report PASS/FAIL,
    one line each, with file/line evidence for any FAIL:
    1. No controller references a BusinessManager, DataManager, or
       DbContext.
    2. No DataManager contains a transition or WIP decision.
    3. CountInProgressForMemberAsync has no project filter.
    4. Every write path sets audit fields.
    5. No hard delete exists on any entity.
    6. WipLimitExceededException maps to 409 exactly once, centrally.
    7. Illegal transitions map to 422.
    8. No entity type appears in any controller signature.
    9. All reads use AsNoTracking.
    10. The IsDeleted global query filter exists on all three entities.

[R] Do NOT fix anything in this step — report only. Fixes happen as
    Edit Mode prompts with their own [B] blocks.

[U] This list is re-run after any future change to the backend.

[B] N/A — read-only step.
```

---

## Execute: Frontend, Six Layers

The board component is a workflow with ordering rules, not just a UI — so it gets the same treatment as the backend: skeleton first, template in slices, methods last, every layer preserving the ones before it.

### Prompt 5.0 — Frontend Context Pre-load

**Mode: Chat**

```
Read these before doing anything, and do not generate any code yet:
- plannerpro-ui/src/app/ (current state)
- The BoardViewModel / WorkItemViewModel shapes from
  src/PlannerPro.Api/Dtos/
- The six API routes from the two controllers

[S] Summarize: the payload shape the board renders, the six endpoints
    with verbs, and which operations can return 409 or 422.
```

### Prompt 5.1 — Layer 1: Signal Skeleton

**Mode: Chat**

```
[S] Create BoardComponent (standalone) as a typed skeleton:
    - Signals: board, loading, error, visibleProjectIds (set),
      draggingItemId, toast
    - Computed: lanes (project × column matrix built from board),
      wipByMember, membersOverLimit, visibleLanes (lanes filtered by
      visibleProjectIds)
    - Injected: a BoardApiService (create its typed methods for the six
      endpoints, signatures matching the API exactly)
    - Every component method as a stub with a typed signature:
      load(), toggleProject(), onDrop(), moveItem(), assignItem(),
      archiveItem(), dismissToast()
    - Empty template in the decorator

[C] Angular 20 standalone, signals for all state, firstValueFrom() to
    bridge HttpClient — per CLAUDE.md.

[R] CRITICAL — Do NOT:
    1. Write any template HTML beyond the bare decorator.
    2. Write any method bodies.
    IMPORTANT — Do NOT:
    3. Introduce any RxJS Subject or BehaviorSubject for component
       state.

[U] Desktop-first internal tool used in standups on a shared screen —
    density over whitespace.

[B] N/A.
```

**Review gate:** signal and method names propagate through Layers 2–6. Read every name.

### Prompt 5.2 — Layer 2: Header, Filters, WIP Strip

**Mode: Agent**

```
[S] Add to the BoardComponent template: the page header, a project
    filter chip row (one chip per project, colored by ColorKey,
    toggling visibleProjectIds), and a team WIP strip — one pill per
    member showing "name current/limit", styled as over-limit when the
    member appears in membersOverLimit.

[C] @if/@for control flow only. Bind exclusively to the Layer 1
    signals and computeds.

[R] CRITICAL — Do NOT:
    1. Compute WIP counts in the template — membersOverLimit and
       wipByMember are the only sources.
    IMPORTANT — Do NOT:
    2. Add template sections for lanes or cards yet.

[U] The WIP strip is the first thing the team lead looks at in
    standup — it is the product's headline feature, above the fold.

[B] All Layer 1 signals, computeds, and method stubs preserved
    unchanged — zero class modifications, template additions only.
```

### Prompt 5.3 — Layer 3: Swimlane Grid

**Mode: Agent**

```
[S] Add the board grid: one swimlane per visible project (lane header:
    project name + item count), five columns per lane (Backlog, Ready,
    InProgress, Review, Done) with column headers and per-column item
    counts. Render empty cell placeholders; cards come in Layer 4.

[C] CSS grid for the five columns; lanes stack vertically. Bind to
    visibleLanes only.

[R] CRITICAL — Do NOT:
    1. Reorder, rename, or omit any of the five columns.
    IMPORTANT — Do NOT:
    2. Add drag-drop wiring yet — Layer 4.

[B] Layers 1–2 preserved unchanged. Template additions only.
```

### Prompt 5.4 — Layer 4: Cards and Drag-Drop

**Mode: Agent**

```
[S] Add the work item card (title, priority badge, assignee initials,
    project color edge) into each cell, and wire Angular CDK drag-drop:
    each (lane, column) cell is a cdkDropList; cells are connected ONLY
    to the other columns within the same lane; onDrop() receives the
    item, target status, and target index.

[C] @angular/cdk/drag-drop. Drop lists identified as
    "{projectId}:{status}".

[R] CRITICAL — Do NOT:
    1. Connect drop lists across lanes — a card must never be draggable
       into another project's swimlane. Cross-lane drag would silently
       reassign the project, which is a data-corruption bug wearing a
       UX feature's clothes.
    IMPORTANT — Do NOT:
    2. Implement onDrop() — it stays a stub until Layer 5.
    3. Visually disable non-adjacent columns during drag — the server
       is the transition authority; the UI does not pre-judge (a 422
       toast is honest; greyed-out columns that are wrong are not).

[B] Layers 1–3 preserved unchanged.
```

### Prompt 5.5 — Layer 5: Methods

**Mode: Chat** (orchestration and failure handling — the subtle layer)

```
[S] Implement all Layer 1 method stubs:
    - load(): fetch board, set loading/error states
    - onDrop(): optimistic move — update the board signal immediately,
      call moveItem(); on 409 or 422, ROLL BACK the optimistic change
      and set toast from the problem-details body (member, limit, count
      for 409; from/to states for 422)
    - toggleProject(), assignItem(), archiveItem(), dismissToast()

[C] async/await with firstValueFrom() in every orchestration method.
    try/catch per method; each failure sets the right signal and
    restores consistent state.

[R] CRITICAL — Do NOT:
    1. Skip the rollback — an optimistic update without a rollback path
       shows the user a move the server rejected, which is the same
       lie the old three-board setup told them.
    2. Re-fetch the entire board as the rollback mechanism — restore
       the pre-drop state you captured; a full re-fetch masks bugs and
       flickers the whole grid.
    IMPORTANT — Do NOT:
    3. Use .subscribe() inside any orchestration method.
    4. Modify the template — if the template needs a change, stop and
       report; that is a Layer 2–4 edit with its own prompt.

[U] Standup usage means moves happen while five people watch a shared
    screen — a wrong-then-corrected card is visible to the whole team,
    so the rollback must be immediate and the toast must say why.

[B] All template markup from Layers 2–4 byte-for-byte identical. All
    signal/computed declarations unchanged. Method bodies only.
```

### Prompt 5.6 — Layer 6: Styles

**Mode: Agent**

```
[S] Add the full component CSS: lane and column layout, card styling,
    drag preview and placeholder states, WIP strip pills with an
    over-limit state, toast, project color edges via CSS custom
    properties set from ColorKey.

[C] Component-scoped CSS. All colors via CSS custom properties defined
    in :host — the only hardcoded values are the project ColorKey
    fallbacks.

[R] IMPORTANT — Do NOT:
    1. Hardcode hex values in hover, focus, animation, or keyframe
       rules — named custom properties only, everywhere, including
       keyframes.
    2. Change any class names used in the template.

[B] Template and class byte-for-byte identical. CSS only.
```

---

## Chain Step 4 — Verify: Frontend

### Prompt 6.1 — Frontend Verify

**Mode: Chat**

```
[S] Re-read the completed BoardComponent and report PASS/FAIL with
    evidence:
    1. No drop list is connected across lanes.
    2. onDrop() captures pre-move state and restores it on 409/422.
    3. No .subscribe() in any orchestration method.
    4. No Subject/BehaviorSubject anywhere in the component.
    5. No localStorage, sessionStorage, or document.cookie.
    6. No *ngIf or *ngFor — @if/@for only.
    7. WIP counts render only from wipByMember/membersOverLimit.
    8. All five columns render in order in every lane.
    9. The 409 toast surfaces member, limit, and current count.
    10. Rollback restores captured state — it does not re-fetch.

[R] Report only — no fixes in this step.
```

---

## Maintenance Pattern — Edit Mode Example

When the component or a service needs a change after the build, the change is its own micro prompt, B-dominant. Example:

### Prompt 7.1 — Add a Guard (Edit Mode)

**Mode: Edit** (select `MoveAsync` in WorkItemBusinessManager first)

```
[S] Add one guard at the top of MoveAsync: if the item's current status
    already equals toStatus and the sortOrder is unchanged, return
    without touching the data manager or emitting an audit write.

[R] CRITICAL — Do NOT:
    1. Change any other method in the file.
    2. Change the public signature of MoveAsync.
    3. Touch the WIP or transition checks — they stay exactly as
       written.

[B] All existing tests pass without modification. Method ordering in
    the file unchanged. Only ADD the guard — no refactoring, zero other
    changes.
```

---

## Running Order

| #   | Prompt | Mode | Commit after |
| --- | --- | --- | --- |
| 0.1 | Solution scaffold | Agent | ✓   |
| 0.2 | Custom instructions | Chat | ✓   |
| 1.1 | Domain context | Chat | —   |
| 2.1 | Backend plan | Chat | — (plan edits go in this doc) |
| 3.1 | L1 contracts | Chat | ✓   |
| 3.2 | L2 data + mapping | Agent | ✓   |
| 3.3 | L3 business rules | Chat | ✓   |
| 3.4 | L4 HTTP + wiring | Agent | ✓   |
| 3.5 | L5 tests | Agent | ✓   |
| 4.1 | Backend verify | Chat | —   |
| 5.0 | Frontend pre-load | Chat | —   |
| 5.1 | L1 signal skeleton | Chat | ✓   |
| 5.2 | L2 header + WIP strip | Agent | ✓   |
| 5.3 | L3 swimlane grid | Agent | ✓   |
| 5.4 | L4 cards + drag-drop | Agent | ✓   |
| 5.5 | L5 methods | Chat | ✓   |
| 5.6 | L6 styles | Agent | ✓   |
| 6.1 | Frontend verify | Chat | —   |
| 7.1+ | Maintenance edits | Edit | ✓ each |

This document is committed at `docs/PLANNERPRO-SCRUB-PROMPTS.md` and updated **before** any change that touches the code it produced. The prompts are the plan; the code is the output.
