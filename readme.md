# Taskify - a task management application

A SpecKit demo 


SpecKit:

https://speckit.org/

## Spec Kit walkthrough

Establish a constitution once per project with /speckit-constitution before starting either path.

Run these specify commands to demonstrate the short-path speckit process:

- /speckit-specify
- /speckit-plan
- /speckit-tasks
- /speckit-implement
- /speckit-converge



Full path — for production features, adding /speckit-clarify, /speckit-checklist, and /speckit-analyze as quality gates:

- /speckit-specify
- /speckit-clarify
- /speckit-plan
- /speckit-checklist
- /speckit-tasks
- /speckit-analyze
- /speckit-implement
- /speckit-converge

**Step 1:** /speckit-constitution — set the ground rules
Establishes the project's guiding principles, which every later step is evaluated against. Run it once up front, passing your principles as arguments.

`/speckit-constitution Taskify is a "Security-First" application. All user inputs must be validated. We use a microservices architecture. Code must be fully documented.`

**Step 2:** /speckit-specify — describe what to build
Creates the feature specification from a natural-language description. Focus on the what and why, not the tech stack.

`/speckit-specify Develop Taskify, a team productivity platform where predefined users create projects, assign tasks, comment, and move tasks across Kanban columns (To Do, In Progress, In Review, Done). Five users (one product manager, four engineers), three sample projects, no login for this first phase.`

Step 3 (OPTIONAL): /speckit-clarify — resolve ambiguities
Asks targeted questions about anything underspecified and folds your answers back into the spec, so you're not planning on top of ambiguity. Run it before planning, optionally with a focus area.

`/speckit-clarify Focus on task card behavior — status changes, comment permissions, and user assignment.`

**Step 4:** /speckit-plan — choose the tech stack
Generates the design artifacts from the spec. This is where implementation detail belongs — provide your tech stack and architecture.

`/speckit-plan Use .NET Aspire with in memory backend. The frontend is Blazor Server with drag-and-drop boards and real-time updates. Expose REST APIs for projects, tasks, and notifications.`

Step 5 (OPTIONAL): /speckit-checklist — validate the spec
Generates a custom quality checklist — "unit tests for your requirements" — to confirm the spec is complete, clear, and consistent before you break the work down. These custom checklists are reviewer-owned requirements-quality review artifacts: mark an item [x] only when the reviewer determines that requirement-quality criterion is satisfied. Checked custom items do not mean implementation work is complete.

`/speckit-checklist`

**Step 6:** /speckit-tasks — break the work down
Generates an actionable, dependency-ordered tasks.md from the design artifacts.

`/speckit-tasks`

Step 7 (OPTIONAL): /speckit-analyze — check consistency
Reports conflicts, gaps, and ambiguities across spec.md, plan.md, and tasks.md. It's read-only — if it flags issues, fix them at the source and re-run before implementing.

`/speckit-analyze`

**Step 8:** /speckit-implement — build it
Executes the tasks in tasks.md in dependency order. Before implementation, it reads checklist checkbox state as a gate and asks before proceeding if any checklist items are unchecked; it does not change any checklist files or markers. The built-in checklists/requirements.md checklist is maintained by /speckit-specify and /speckit-clarify, while custom checklists remain reviewer-owned. Run it once to build everything, or scope it to one phase at a time for large features.

`/speckit-implement`

**Step 9:* /speckit-converge — verify completeness
Checks the codebase against the spec, plan, and tasks. If it finds gaps, it appends new tasks to tasks.md; run `/speckit-implement` and `/speckit-converge` again until it reports Converged. Otherwise you're done — proceed to review or open a PR.
