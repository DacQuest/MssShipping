# MssShipping — Magna Seating Mississauga (MSS)

**DFX project.** If the DFX framework context was not auto-injected at session start (look for
an "=== DFX framework context" block in your context), read
`C:\Customers\DacQuest\FrameWorks\DFX20\Source\.claude\CLAUDE-DFX.md` before doing any work here.
(The inject hook only runs in sessions launched from this repo; sessions launched from
C:\Customers must read the file explicitly — cross-repo `@imports` do not expand.)

Shipping system for Mississauga.
- Solution `MssShipping.sln`; namespace prefix `Mss.*`; site config
  `Configuration\MssShipping.config` (variant: `_LOCAL`, not touched since 4523400 and behind
  the main config).
- Hosts: ShippingService, ShippingManager/ShippingAdmin, ShippingAgent; operator client
  LoadDirectorClient (instances Upper, Lower; there is no TrailerLoadClient project);
  Mss.OfflineSystemEventViewer.

## Team & safety rules
- This system drives live plant equipment (PLCs, cranes) and a production SQL Server
  database. Never run against, or edit deployed config in, this site's `System\` folder
  (the deployed runtime, which lives outside this repo) unless explicitly asked.
- The `C:\Customers\<Customer>\<Site>\<System>\Source` layout is load-bearing — projects
  reference the framework's built assemblies by relative HintPath — so the folder layout
  must not be rearranged.

## Project-specific notes
Verified against the code at aca27d5.
- **Committed config is not a production config.** At HEAD the connection strings use the
  `Dev*` aliases (localhost) and `ServerIPAddress` is loopback; `Live*` aliases and
  `ProductionServerIPAddress` sit alongside, and aca27d5 switched back from them. The deployed
  config was not compared.
- **Builds write to `System\`:** every project has OutputPath `..\..\System\DebugBuild\` (or
  `ReleaseBuild\`) and a post-build copy to `..\System\$(ConfigurationName)`. Don't compile-check
  without asking. Apps load `..\Configuration\MssShipping.config` (App.config); label definitions
  come from `..\Labels`, which is not in this repo.
- Plant: 4 cranes (`Mss.Operations.Crane`), 1104 bins (2 sides x 23 x 6 per crane), 3 Assignment
  operations; Router x4, LoadDirector, RecircRouter, RecircBuffer, Purge, Transfer on each of the
  Upper and Lower levels; TrailerLoadA/B. Sizing is commented out of the config. All PLC devices
  share one `PlcIPAddress` over ABLogix.
- Slug flow: two slugs, `SlugA`/`SlugB` (`SlugManager` picks the target for broadcast release),
  `LoadSize` 54 (27 per level, 3 lanes). When a load completes, TrailerLoad needs a valid trailer
  number from its PLC tag (else AwaitingTrailerNumber), then tries `TryAutoAcceptLoad` and prints
  the load label.
- MES (`MesInterfaceService`, polled): broadcast 300 s, hold codes 3600 s, status changes 30 s,
  broadcast coverage 60 s (wrapper default). Coverage does a delete + insert on
  `SHIP_BroadcastCoverage` over `MesConnectionString`; no script in `MesInterfaceSqlScripts`
  creates that table.
- Crane pick order (alias `CranePickFunctionPriority`): PurgePick, Stack1Pick, Stack2Pick,
  LoadPick, Audit.
- Recirc buffer off: both LoadDirectors set the literal `RecircBufferEnabled:=false` (the alias of
  that name is no longer read) and `AutoReleaseNonLoadPallets:=false`.
- Label printing is manual-printer only: `Upper/LowerAutoLabelPrinterEnabled` are false and the auto
  printers are out of the LoadDirector device sets. Custom driver: `Mss.Operations.IplPrinterDriver`.
- `PlcTagService` is the one service with StartMode Manual. The `PlcTags` collection it feeds is
  empty until it is started.
- DFX: references bin\Debug assemblies by HintPath (.NET 4.7.2). Every ABLogix device sets
  `RoutePath:=@:PlcRoutePath` (0) and `UpdatePeriodMilliseconds:=500`, so DFX's changed defaults
  for those two parameters (ecd61dd and earlier) don't affect it.
- **MES broadcast fetch (2026-11-28, ported from LapShipping audit B6):** queue rows are read
  oldest first; permanently bad rows (no header, rotation at or below LastCsnReleased, not exactly
  one Row 1 / Row 2 detail) are marked processed and logged; rows are marked processed in MES only
  after `DataLayer.ReceiveBroadcast` (`MesInterface.TryMarkBroadcastQueueProcessed`), so a failure
  re-fetches instead of losing rows. Rows with a wrong detail count are left for the next poll.
- **Stuck Picking (2026-11-28, ported from LapShipping audit B8):** `DataLayer.CleanUpAllocatedBins`
  (called in the crane's AwaitingGetTask) rolls back any slug position still Picking on that
  crane, on either slug, before taking its allocated bins offline.
- **Handler guards (2026-11-28, ported from LapShipping audit S1):** DFX catches nothing thrown by a
  message, timer or tag handler, so one exception halts the service thread. `Utils.TryRun` /
  `Utils.RunCommand` (Mss.Common, tested in `UtilsTests`) log it instead and, for commands, still
  answer the view. Used by every CommandService command, PlcTagService's tag update (its write
  handler already had a try/catch), ShortageCalculatorService, the MES coverage timer,
  TrailerLoad's Accept and reprint, and LoadDirector's two label requests. Operation tag and
  timer handlers are still unguarded.
- **Orphan status-change row (2026-11-28, ported from LapShipping audit B7):** a `SHIP_StatusChangeQueue`
  row with no `SHIP_StatusChange` detail gets an Error and is skipped, so it is written back and not
  fetched again. `_ProcessPalletStatusChanges` now runs through `Utils.TryRun`; before, that throw
  halted MesInterfaceService.
- **Crane replies (2026-11-28, ported from LapShipping S6 and f7b9064):** any other negative reply
  during a GET or PUT wait faults instead of waiting for ever; AwaitingGetTask sends a pallet still
  on the deck to the start-up recovery instead of a GET (before `CleanUpAllocatedBins`); a -4 on a
  conveyor location faults (`LocationToNodeIndex` gives a negative index for conveyors: out of range
  on Crane 1, another crane's bin on Cranes 2-4); a -3 on a Store remembers that level's inbound
  pallet ID and skips Stores from that level until the conveyor reports a different ID or none.
- **SQL connect timeout and printers (2026-11-28, ported from LapShipping S3, S5):** `Connect Timeout=5`
  on the Dev and Live mirror, archive and MES connection strings. MES is included because, unlike
  LAP, `TryAcceptLoad` sends the load to MES (`_SendLoadToMes`) inside `_LockAll`, as well as
  archiving it. `FaultOnInitFailure="false"` on all four label printers: an operation starts
  without a printer that is off, and `LoadDirector`'s print paths fault only on an actual print.
- **Label printing failures (2026-11-28, ported from LapShipping audit S7):** `IplPrinterDriver.WriteHardwareTag`
  throws (instead of logging and returning) when the label data has no definition name or the
  definition isn't loaded, so the Load Director's print paths fault; `LabelPrinterTesterView` catches
  and shows it. LAP's scan warning isn't ported: MSS doesn't verify label scans.
- **Manual release (2026-11-28, ported from LapShipping audit S2):** `TryReleaseBroadcast` refuses
  a count larger than the target slug's open positions before changing anything. Unlike LAP's,
  MSS's `Slug.WaitingCount` is 0 for a cleared slug (positions Invalid), so "open" is
  `Cleared ? LoadSize : WaitingCount`, matching `_ReleaseBroadcast`.
- **MES status changes (2026-11-29, ported from LapShipping audit S10):** `ProcessStatusChangeRequests`
  tries storage, the Upper PIT, the Lower PIT and the Assignment PIT in turn, moving on only while
  the pallet hasn't been found (false with no error). An error from one place, such as an invalid
  hold code or the invalid-PIT-code purge, is kept and written back to MES; before, the next
  lookup reset it, so MES was told the pallet was not found.
  `MesInterfaceService._ProcessPalletStatusChanges` keeps applied requests whose write-back
  failed (`_unconfirmedRequests`, by QueueID), retries the write-back each poll and never applies
  them again; `TryFetchStatusChangeRequests` returns true with an empty list when nothing is
  pending, and a failed fetch keeps the set. Before, the write-back result was ignored, so after a
  failed write-back the same changes were applied again on every poll.
- **Operator feedback (2026-11-30, ported from LapShipping audit S11):** only the slug's `TrailerLoad`
  answers `SlugsView`'s Accept, and it doesn't answer while stopped, so the timeout message says to
  check that it is running. Without a valid trailer number `_AcceptLoad_OnMessage` now replies with an
  error; it used to return silently, so the view timed out. `SlugsView2` isn't configured and keeps
  the old text. `LoadDirector._ReprintShippingLabel` (after its level
  filter) logs a Warning ("not running") instead of throwing when `DataLayer` is null (start failed or
  stopped; line operations clear `DataLayer` on stop but leave `SlugA`/`SlugB` set). TrailerLoad's
  load-label reprint forwards to the Lower Load Director, which subscribes only while running, so it
  is dropped silently when that one isn't running.
- **Manual PLC tag writes (2026-12-02, ported from LapShipping audit S11):** `PlcTagWriteForm` doesn't
  write to the PLC; it sets the new value and `WriteTag = true` on the `PlcTags` row, and
  `PlcTagService` does the write. Before marking the row, the form `SyncPublish`es
  `Constant.PlcTagServicePingMessageTopicName` (5 s) and refuses with a message if nothing answers;
  `PlcTagService.AutoSubscribe` answers it, so a stopped or halted service doesn't. DFX's own service
  ping needs the host computer and app instance name, so it wasn't usable. A ping during `OnStart` can
  time out. The form still closes before the write happens. `XDevice.WriteTag` returning false (command
  tag, read-only, type mismatch, failed validation) now logs a Warning under `PlcTags`. A failed PLC
  write doesn't return false: the ABLogix driver catches ASComm's exception itself and logs it under
  the hardware tag name (DFX `XABLogixDeviceDriver.cs:160-172`). `WriteTag` stays true after a failed
  write, or a write of the current value, until the PLC sends a new value.
  Typed values (2026-12-02, ported from LapShipping): an empty or whitespace-only value is refused
  with a message (it used to return silently). A String tag is cleared only through the "Write an
  empty string" check box, shown only for String tags. A String value with leading or trailing
  whitespace is written as typed after a Yes/No confirmation (default No). The decision is
  `PlcStringValue.Classify` (Mss.Common, tested in `PlcStringValueTests`).
- **Accept's archive write (2026-12-02, ported from LapShipping audit S3):** `LoadArchive.ArchiveLoadData`
  (inside `_LockAll`) now opens its connection explicitly, sets `SET LOCK_TIMEOUT`
  (`Constant.ArchiveLockTimeoutMilliseconds`, 5 s) and runs every insert in one transaction, as LAP
  does. Before, Dapper opened a pooled connection per insert and each insert committed on its own, so
  a failure partway left a partial archive. A blocked insert now fails (error 1222) and rolls the whole
  archive back. The explicit `Open` is needed for the timeout too: the pool's `sp_reset_connection`
  resets `LOCK_TIMEOUT`.
  Accept archives before `_SendLoadToMes`, so a failed MES send leaves the load archived and the
  operator's retried Accept used to archive it again (the archive tables have no unique `LoadNumber`).
  Since 2026-12-02 `ArchiveLoadData` first checks for a `LoadArchive` row with that `LoadNumber` (load
  numbers are unique: `NextLoadNumber` is max + 1) and, if found, logs a Notification and returns
  true without inserting. `_WriteLoadDataToMes` writes `SHIP_LoadHeader`, the `SHIP_LoadDetail` rows and
  the `SHIP_LoadQueue` row in one transaction; before, a failure partway left a header and details
  (no queue row) in MES, and the retry wrote a second header. The MES send is plain INSERTs on the
  MES connection, under `_LockAll`; it sets `SET LOCK_TIMEOUT` (`Constant.MesLockTimeoutMilliseconds`,
  5 s) right after `Open`, so a blocked insert fails and rolls back instead of waiting up to 30 s.
- **PickedOn (2026-11-29, ported from LapShipping audit S10):** `LoadItem.PickedOn` is set when a
  position takes its pallet (the crane load pick and the hot-job assignment). It was never set,
  so the position details showed no "Picked On" and the archive stored the default.
- **Semi-Auto PUT of an unknown pallet (2026-11-29, ported from LapShipping f7b9064):** with no
  current pallet (the operation started or rewound in Semi-Auto with a pallet on the crane),
  `_ProcessSemiAutoPut` publishes a Warning and leaves storage alone. It always resets
  `SemiAutoPutLocation`: the tag handler ignores 0, and a location left set blocked every later
  Semi-Auto GET until a restart.
- **Recovered PUT (2026-11-28, ported from LapShipping audit B9):** on start-up recovery of a
  pallet on the deck whose bin is PutAllocated, `RecoveringOnboardPalletStateHandler` sends the
  PUT to that bin and waits in AwaitingPutCompleted, as LAP does. It used to go through
  `DoGetCompleted`/AssigningPutTask, which allocated a new bin and left the allocated one holding
  the pallet's data until `CleanUpAllocatedBins` took it offline for audit.
- **Close Load (2026-11-28, ported from LapShipping audit S10):** `TryCloseLoad` refuses a Close
  when the slug has no Waiting positions (a done or cleared load); `SlugProxy.CanCloseLoad`
  already enabled Close only then. When closing finishes the load, the slug's
  `SlugALoadCompletedOn`/`SlugBLoadCompletedOn` is set through `_SetLoadCompletedOn`, shared
  with `TrySetDone`. Closing is a human decision and must be followed by one, a manual Accept
  or a Reopen (Jon), so `TryAutoAcceptLoad` skips a closed load (`Slug.Closed`: not cleared
  and any position Invalid; only Close makes Invalid positions, because the first release
  sets every unfilled position to Waiting). `TrailerLoad` auto-accepts from the PLC
  level-completed tags, so with a closed load it waits in `AwaitingLoadAccepted`. A load closed
  and then reopened may also need a manual Accept, if `TrailerLoad` moved on meanwhile.
- **Missing broadcasts (2026-12-03):** `Broadcast._InsertMissingBroadcasts` runs on every
  `GetCurrentBroadcastItems` call. It replaces each rotation whose records aren't valid
  (`_AreValidRotationItems`) with a Skip or Missing placeholder, as before. It now refuses to fill
  a gap larger than the collection's `ItemCount` and logs one Error. It writes without per-item
  change notifications and Touches once after the unlock. It logs a Warning for each rotation
  whose received records it throws away, one summary Warning for the placeholders added, and an
  Error if the collection is full. The decision logic is the static
  `_FindRotationsNeedingPlaceholder`, tested in `BroadcastTests`.
- **Broadcast collection full (2026-12-04, ported from LapShipping audit S12):** `PurgeOldBroadcast`
  frees only Shipped and Skip broadcasts, so about 2000 waiting or in-progress broadcasts fill the
  collection. `ReceiveBroadcast` stores in order and stops at the first that doesn't fit
  (`Broadcast.StoreInOrder`), and returns the stored CSNs. `LargestRotationReceived` goes up only to
  the last rotation stored in full (`Broadcast.LargestStoredRotation`): a queue row gives one broadcast
  (Row 1 only) or two (Row 1 and Row 2), and a rotation with Row 1 stored but not Row 2 must stay above
  it, or `_InsertMissingBroadcasts` would replace it with a placeholder. `_FetchBroadcast` marks
  processed in MES only rejected rows and rows whose broadcasts were all stored
  (`Broadcast.SelectFullyStored`), so the rest are fetched again later. All three are tested in
  `BroadcastTests`. Before, those rows were marked processed anyway and gap fill later turned them into
  Missing placeholders, where release stopped.

## Keeping this file fresh
Update this file in the same session whenever source changes alter the facts above **or** your
understanding of this system's purpose, behavior, or quirks evolves through working here — even
in sessions that change no code.