namespace HeistLog.Tests.Sheets;

/// <summary>
/// The full field-reference template exercising every field type. Shared by the
/// validator, resolver, and controller tests. Mirrors the shipped
/// heistlog-field-reference.yaml.
/// </summary>
public static class ValidTemplates
{
    public const string FullCrew = """
        meta:
          game: HeistLog
          sheet_type: reference
          version: "1.0"
        sections:
          - id: text_fields
            label: TEXT
            fields:
              - { id: text_labeled, label: Labeled text, type: text }
              - { id: text_unlabeled, type: text }
              - { id: text_default, label: Text with default, type: text, default: "preset value" }
          - id: number_fields
            label: NUMBER
            fields:
              - { id: num_bounded, label: Bounded (0-10), type: number, min: 0, max: 10 }
              - { id: num_max_only, label: Max only, type: number, max: 5 }
              - { id: num_min_only, label: Min only, type: number, min: 1 }
              - { id: num_unbounded, label: Unbounded, type: number }
              - { id: num_default, label: With default, type: number, min: 0, max: 100, default: 7 }
          - id: checkbox_fields
            label: CHECKBOX
            fields:
              - { id: check_labeled, label: Labeled checkbox, type: checkbox }
              - { id: check_unlabeled, type: checkbox }
          - id: checkbox_group_fields
            label: CHECKBOX GROUP
            fields:
              - { id: cbgroup_one, label: Single box, type: checkbox-group, count: 1 }
              - { id: cbgroup_four, label: Four boxes, type: checkbox-group, count: 4 }
          - id: radio_fields
            label: RADIO
            fields:
              - { id: radio_two, label: Two options, type: radio, options: [Off, On] }
              - { id: radio_many, label: Many options, type: radio, options: [Alpha, Beta, Gamma, Delta] }
              - { id: radio_unlabeled, type: radio, options: [Yes, No] }
          - id: badge_fields
            label: BADGE SET
            fields:
              - { id: badges_simple, label: Simple badges, type: badge-set, badges: [Ready, Active, Locked] }
              - { id: badges_multiword, label: Multi-word badges, type: badge-set, badges: [In Progress, Paused, Fully Cleared] }
          - id: track_fields
            label: TRACK
            fields:
              - { id: track_labeled, label: Labeled track, type: track, max: 4 }
              - { id: track_unlabeled, type: track, max: 6 }
              - { id: track_single, label: Single box, type: track, max: 1 }
              - { id: track_large, label: Large track, type: track, max: 10 }
          - id: dual_track_fields
            label: DUAL TRACK
            fields:
              - id: dual_symmetric
                type: dual-track
                max: 8
                left:  { id: left_val, label: Left value, color: gold }
                right: { id: right_val, label: Right value, color: blue }
              - id: dual_asymmetric
                type: dual-track
                max: 10
                left:  { id: primary, label: Primary, color: red }
                right: { id: secondary, label: Secondary, max: 4, color: green }
              - id: dual_purple
                type: dual-track
                max: 6
                left:  { id: lo, label: Low, color: purple }
                right: { id: hi, label: High, color: gold }
          - id: notes_fields
            label: NOTES
            fields:
              - { id: notes_custom, label: Notes with custom button, type: notes, add_label: "+ Add entry" }
              - { id: notes_default, label: Notes with default button, type: notes }
          - id: option_list_fields
            label: OPTION LIST
            fields:
              - id: options_demo
                type: option-list
                choices:
                  - { id: opt_described, label: Described option, description: "An option that carries a description." }
                  - { id: opt_plain, label: Plain option }
                  - { id: opt_counted, label: Counted option, count: 3 }
                  - { id: opt_counted_described, label: Counted described, description: "Take it multiple times.", count: 2 }
          - id: grid_fields
            label: GRID
            fields:
              - id: grid_connected
                type: grid
                rows: 2
                cols: 3
                cells:
                  - { row: 1, col: 1, label: Anchor, fixed: true }
                  - { row: 1, col: 2, label: Node B, description: "has a description" }
                  - { row: 1, col: 3, label: Node C }
                  - { row: 2, col: 2, label: Node D, description: "" }
                connections:
                  - [ [1, 1], [1, 2] ]
                  - [ [1, 2], [1, 3] ]
                  - [ [1, 2], [2, 2] ]
              - id: grid_plain
                type: grid
                rows: 1
                cols: 2
                cells:
                  - { row: 1, col: 1, label: Cell one }
                  - { row: 1, col: 2, label: Cell two }
          - id: xp_fields
            label: XP SECTION
            fields:
              - id: xp_demo
                type: xp-section
                track: { max: 8 }
                prompts:
                  - { text: "Complete a {objective} objective.", blank_id: objective }
                  - { text: "A static reminder prompt with no blank." }
          - id: repeatable_fields
            label: REPEATABLE
            fields:
              - id: rows_fixed
                label: Fixed rows
                type: repeatable
                count: 3
                item_fields:
                  - { id: done, type: checkbox }
                  - { id: entry, type: text }
                items:
                  - { entry: "Preset row", done: true }
              - id: blocks_dynamic
                label: Dynamic blocks
                type: repeatable
                item_fields:
                  - { id: kind, type: radio, options: [Type A, Type B] }
                  - { id: flags, type: badge-set, badges: [Alert, Tired, Boosted] }
                  - { id: active, type: checkbox }
                  - { id: block_notes, type: text }
          - id: nested_demo
            label: NESTED SECTION
            fields:
              - { id: loose_check, label: Loose checkbox, type: checkbox }
              - { id: loose_text, label: Loose text, type: text }
              - id: sub_group
                label: Sub-group
                type: section
                fields:
                  - { id: sub_track, label: Sub track, type: track, max: 4 }
                  - { id: sub_check, label: Sub checkbox, type: checkbox-group, count: 2 }

          - id: text_table_fields
            label: TEXT TABLE
            fields:
              - id: harm
                label: Harm-style table
                type: text-table
                table_rows:
                  - id: severe
                    label: "3"
                    note: "Need help"
                    cells:
                      - { id: a, placeholder: "Severe" }
                  - id: moderate
                    label: "2"
                    note: "-1d"
                    cells:
                      - { id: a }
                  - id: lesser
                    label: "1"
                    note: "Less effect"
                    cells:
                      - { id: a }
                      - { id: b }
              - id: loadout
                label: Widths, captions and descriptions
                type: text-table
                table_rows:
                  - id: main
                    label: "★"
                    note: "Main hand"
                    cells:
                      - { id: weapon, label: Weapon, width: 3, placeholder: "e.g. heavy club" }
                      - { id: load, label: Load, width: 1, default: "1" }
                  - id: pack
                    label: "◆"
                    note: "Pack"
                    description: "Three slots: anything you can carry on your back."
                    cells:
                      - { id: a, label: Item }
                      - { id: b, label: Item }
                      - { id: c, label: Item }

          - id: clock_fields
            label: CLOCK
            fields:
              - { id: clock_gold, label: Four (gold), type: clock, segments: 4, default: 1 }
              - { id: clock_red, label: Six (red), type: clock, segments: 6, color: red }
              - { id: clock_blue, label: Eight (blue), type: clock, segments: 8, color: blue }
              - { id: clock_green, label: Five (green), type: clock, segments: 5, color: green }
              - { id: clock_track, label: Track beside clocks, type: track, max: 4 }

          - id: triangle_fields
            label: TRIANGLE TOGGLE
            fields:
              - { id: tri_one, label: First line, type: triangle-toggle }
              - { id: tri_two, label: Second line, type: triangle-toggle }
              - { id: tri_purple, label: Purple line, type: triangle-toggle, color: purple }
        """;
}
