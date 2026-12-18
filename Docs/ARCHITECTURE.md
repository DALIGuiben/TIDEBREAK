# Architecture

```mermaid
flowchart TD
    Editor[ProjectTools] --> Data[MissionDefinition assets]
    Editor --> Scene[Bootstrap scene]
    Scene --> Presentation[GameBootstrap]
    Data --> Session[GameSession]
    Presentation --> Session
    Session --> Wallet
    Session --> Shot[Typed Shot event]
    Shot --> Presentation
    Presentation --> Save[SaveService / JSON and backup]
```

GameSession is an explicitly ticked simulation separated from MonoBehaviour presentation. It owns enemies, construction, upgrade transactions, targeting, route movement and wave state. Its tick accepts a delta, enabling pause and speed controls without freezing menus. Data is ScriptableObject based. Combat filters target domains, applies armor, marks deaths once, then pays rewards and removes resolved enemies.

GameBootstrap currently combines view synchronization, input and prototype UI. It should be split into dedicated presenters and input controllers as the validated slice expands. Original raster art is generated once at runtime. Enemy sprite views and shot renderers are reused up to the battle's peak population; simulation enemy instances still allocate on spawn.

SaveService validates basic progression ranges and schema version, reads the backup if the primary is corrupted and uses temporary-file replacement for writes. Android filesystem behavior remains untested. Only completed first-mission results are persisted; live battles are not restored.

Core, Editor and EditMode tests have separate assembly definitions. Unity creates .meta files through import; none are fabricated. Generated asset GUIDs become stable once imported and tracked.
