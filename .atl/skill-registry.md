# Skill Registry

Generated: 2026-06-05
Source: ~/.config/opencode/skills/

## User Skills

### Non-SDD Skills (auto-load by context)

| Skill | Trigger | Path |
|-------|---------|------|
| go-testing | Go tests, Bubbletea TUI testing, teatest | `~/.config/opencode/skills/go-testing/SKILL.md` |
| skill-creator | Creating new AI agent skills, adding agent instructions, documenting patterns for AI | `~/.config/opencode/skills/skill-creator/SKILL.md` |
| branch-pr | Creating a pull request, opening a PR, preparing changes for review | `~/.config/opencode/skills/branch-pr/SKILL.md` |
| issue-creation | Creating a GitHub issue, reporting a bug, requesting a feature | `~/.config/opencode/skills/issue-creation/SKILL.md` |
| judgment-day | "judgment day", "review adversarial", "dual review", "doble review", "juzgar", "que lo juzguen" | `~/.config/opencode/skills/judgment-day/SKILL.md` |
| comment-writer | Drafting/posting feedback, review comments, maintainer replies, Slack messages, GitHub comments | `~/.config/opencode/skills/comment-writer/SKILL.md` |
| cognitive-doc-design | Writing guides, READMEs, RFCs, onboarding docs, architecture docs, review-facing documentation | `~/.config/opencode/skills/cognitive-doc-design/SKILL.md` |
| work-unit-commits | Implementing a change, preparing commits, splitting PRs, planning chained or stacked PRs | `~/.config/opencode/skills/work-unit-commits/SKILL.md` |
| gentle-ai-chained-pr | PR exceeds 400 changed lines, planning chained PRs, stacked PRs, reviewable slices | `~/.config/opencode/skills/chained-pr/SKILL.md` |
| skill-registry | "update skills", "skill registry", "actualizar skills", "update registry" | `~/.config/opencode/skills/skill-registry/SKILL.md` |

### SDD Skills (orchestrator-controlled)

| Skill | Phase | Path |
|-------|-------|------|
| sdd-init | Initialization | `~/.config/opencode/skills/sdd-init/SKILL.md` |
| sdd-explore | Exploration | `~/.config/opencode/skills/sdd-explore/SKILL.md` |
| sdd-propose | Proposal | `~/.config/opencode/skills/sdd-propose/SKILL.md` |
| sdd-spec | Specification | `~/.config/opencode/skills/sdd-spec/SKILL.md` |
| sdd-design | Design | `~/.config/opencode/skills/sdd-design/SKILL.md` |
| sdd-tasks | Task breakdown | `~/.config/opencode/skills/sdd-tasks/SKILL.md` |
| sdd-apply | Implementation | `~/.config/opencode/skills/sdd-apply/SKILL.md` |
| sdd-verify | Verification | `~/.config/opencode/skills/sdd-verify/SKILL.md` |
| sdd-archive | Archive | `~/.config/opencode/skills/sdd-archive/SKILL.md` |
| sdd-onboard | Onboarding walkthrough | `~/.config/opencode/skills/sdd-onboard/SKILL.md` |

### Shared References

| Reference | Path |
|-----------|------|
| _shared | `~/.config/opencode/skills/_shared/SKILL.md` |

## Project Conventions

| Convention | Path | Status |
|------------|------|--------|
| AGENTS.md | `~/.config/opencode/AGENTS.md` | Global |
| opencode.json | `~/.config/opencode/opencode.json` | Global config |

**Project-level conventions**: None detected (no project-level AGENTS.md, .cursorrules, GEMINI.md, or copilot-instructions.md).

## Compact Rules

### go-testing
- Use `gotestsum` or `go test ./...` for running tests
- Use `teatest` for Bubbletea TUI testing
- Follow table-driven test patterns

### skill-creator
- Agent Skills spec format
- Frontmatter with name, description, trigger, license, metadata
- Allowed-tools declaration

### branch-pr
- Issue-first enforcement (require issue before PR)
- Follow conventional commits

### issue-creation
- Issue template with description, acceptance criteria, reproduction steps
- Label management

### judgment-day
- Launch 2 independent judge sub-agents
- Synthesize findings, apply fixes, re-judge
- Escalate after 2 iterations

### comment-writer
- Warm, direct, human tone
- Match user's language (Spanish → Rioplatense voseo, English → warm)
- Structure: validate, explain, correct

### cognitive-doc-design
- Progressive disclosure
- Chunking and signposting
- Recognition over recall
- Tables and checklists

### work-unit-commits
- Commit = deliverable work unit
- Tests and docs beside the code they verify
- NOT file-type batches

### gentle-ai-chained-pr
- 400-line cognitive review budget
- Chained/stacked PRs for large changes
- Each PR independently reviewable

### skill-registry
- Scan user skills directories
- Read frontmatter triggers
- Deduplicate by name
- Write .atl/skill-registry.md
- Save to engram if available
