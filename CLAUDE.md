# Tweakium · notes for Claude

## UI / Design

- Read `DESIGN.md` before you create or change a UI component. Only use its tokens: no hard-coded colour, size or duration.
- Auditing, cleaning or polishing an interface: use the `design-kit-ui-audit` skill, which loads the right module when needed.
- New multi-screen product or full redesign of a flow, only when explicitly asked: Plan Mode, then the `design-kit:chief-of-staff` agent.
- Tweakium is WPF (C#), not CSS: the "CSS variables" of `DESIGN.md` are the `Coul.*` and `Teinte.*` constants, `Coul.Rubrique(...)` and the XAML styles listed in its section 5. Write colours in their Noir value through `Coul.P` (themed) or `Coul.Fixe` (fixed), and never add a hex value that is not in that list.
