namespace HeistLog.Tests.Sheets;

/// <summary>
/// A full BitD Shadows crew template exercising every field type. Shared by the
/// validator, resolver, and bundled-template tests. Mirrors the shipped YAML.
/// </summary>
public static class ValidTemplates
{
    public const string FullCrew = """
        meta:
          game: "Blades in the Dark"
          sheet_type: crew
          variant: Shadows
          version: "1.0"
        sections:
          - id: header
            label: HEADER
            fields:
              - { id: name, label: NAME, type: text }
              - { id: reputation_name, label: REPUTATION, type: text }
          - id: status
            label: STATUS
            fields:
              - id: rep_track
                type: dual-track
                max: 12
                left:  { id: rep, label: REP, color: gold }
                right: { id: turf, label: TURF, max: 6, color: blue }
              - id: hold
                label: HOLD
                type: radio
                options: [Weak, Strong]
              - id: tier
                label: TIER
                type: track
                max: 4
              - id: heat_wanted
                type: dual-track
                max: 9
                left:  { id: heat, label: HEAT, color: red }
                right: { id: wanted, label: WANTED, max: 4, color: gold }
              - id: coin
                label: COIN
                type: track
                max: 4
          - id: abilities
            label: SPECIAL ABILITIES
            fields:
              - id: special_abilities
                type: option-list
                choices:
                  - { id: deadly, label: Deadly, description: "Each PC gets +1 harm tier." }
                  - { id: veteran, label: Veteran, description: "Ability from another crew.", count: 2 }
              - id: crew_size
                label: SIZE
                type: number
                min: 0
                max: 12
          - id: turf_map
            label: TURF
            fields:
              - id: turf
                type: grid
                rows: 2
                cols: 2
                cells:
                  - { row: 1, col: 1, label: Lair, fixed: true }
                  - { row: 1, col: 2, label: Docks, description: "the wharf" }
                  - { row: 2, col: 2, label: Tavern }
                connections:
                  - [ [1, 1], [1, 2] ]
                  - [ [1, 2], [2, 2] ]
          - id: xp
            label: CREW XP
            fields:
              - id: crew_xp
                type: xp-section
                track: { max: 8 }
                prompts:
                  - { text: "Execute a successful {operation_type} operation.", blank_id: operation_type }
                  - { text: "Contend with challenges above your station." }
          - id: contacts
            label: CONTACTS
            fields:
              - id: contacts
                type: repeatable
                count: 4
                item_fields:
                  - { id: marked, type: checkbox }
                  - { id: name, type: text }
                items:
                  - { name: "Dowler, an explorer", marked: true }
          - id: cohorts
            label: COHORTS
            fields:
              - id: cohorts
                type: repeatable
                item_fields:
                  - { id: kind, type: radio, options: [Gang, Expert] }
                  - { id: status, type: badge-set, badges: [Weak, Impaired, Broken, Armor] }
                  - { id: cohort_notes, type: text }
          - id: upgrades
            label: UPGRADES
            fields:
              - { id: elite_skulks, label: Elite Skulks, type: checkbox }
              - id: lair
                label: LAIR
                type: section
                fields:
                  - { id: carriage, label: Carriage, type: checkbox-group, count: 2 }
                  - { id: workshop, label: Workshop, type: checkbox }
          - id: notes_area
            label: NOTES
            fields:
              - { id: crew_notes, label: NOTES, type: notes, add_label: "+ Add note" }
        """;
}
