# GlobalStaffing Agent Routing

This repository keeps most project-specific agent guidance in `.cursor/rules/` and `.cursor/skills/`.
Read this file first, then load only the relevant `.cursor` files for the current task.

## Default Read Order

For any non-trivial coding task:

1. Read `.cursor/rules/general.mdc`.
2. Read `.cursor/rules/utilities-reuse.mdc`.
3. Read `.cursor/rules/project-overview.mdc` if you need project structure, stack, aliases, or folder ownership.

Do not bulk-read the entire `.cursor/` folder. Load only the rule or skill files that match the task.

## Rule Routing

Read these additional rule files when the task matches:

- Svelte component changes: `.cursor/rules/svelte-files.mdc`
- `services.ts` changes: `.cursor/rules/services-ts.mdc`
- Input fields, numeric bindings, address autocomplete: `.cursor/rules/input-component.mdc`
- Dropdown UX, async options, optional selections: `.cursor/rules/dropdown-component.mdc`
- Button usage, icons, loading states: `.cursor/rules/button-component.mdc`
- Styling, classes, CSS, icon styling: `.cursor/rules/design.mdc`
- Mobile slider or wizard flows: `.cursor/rules/mobile-slider-wizard.mdc`
- Scroll containers, sticky/fixed layout, `allowScroll`: `.cursor/rules/base-shell-containers-scrolling.mdc`

If any rule refers to `styling.mdc`, use `.cursor/rules/design.mdc`. That is the active style rule file in this repo.

## Skill Routing

Use skills only when the task clearly matches the skill scope:

- General UX for forms, async controls, validation, loading/empty/error/retry states:
  `.cursor/skills/ux-general-guardrails/SKILL.md`

Current note:

- `.cursor/skills/integration-form-ux-guardrails/` currently has no `SKILL.md`. Ignore it unless a skill file is added later.

## Plans Folder

Files in `.cursor/plans/` are reference material, not standing instructions.

- Read a plan only when the task directly overlaps that plan's topic.
- Do not treat plans as higher priority than `AGENTS.md`, `.cursor/rules`, or the existing codebase.
- Do not load unrelated plans by default.

## Precedence

When instructions overlap, follow this order:

1. Direct user request
2. `AGENTS.md`
3. Relevant `.cursor/rules/*.mdc`
4. Relevant `.cursor/skills/*/SKILL.md`
5. Existing local code patterns

## Working Style Expected In This Repo

- Reuse `src/lib/components/elements/` before introducing native HTML or new shared components.
- Reuse or extend `$services/utilities/` before creating local helpers.
- Keep business logic in `services.ts`; keep `.svelte` files focused on UI wiring.
- Make the smallest safe change and avoid unrelated refactors.
