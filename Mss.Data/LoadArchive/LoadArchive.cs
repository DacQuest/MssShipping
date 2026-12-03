using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.SqlClient;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DacQuest.DFX.Core;
using MicroOrm.Dapper.Repositories.Attributes;
using MicroOrm.Dapper.Repositories.Attributes.Joins;
using Mss.Common;
using Mss.Collections;
using System.Data;
using DacQuest.DFX.Core.Configuration;
using DacQuest.DFX.Core.SystemEvents;
using Dapper;

namespace Mss.Data.LoadArchive
{
    [Table("LoadArchive")]
    public class LoadArchive
    {
        [Key, Identity]
        public int ID { get; set; }
        public DateTime ArchivedOn { get; set; } = Constant.BeginningOfTime;
        public int LoadNumber { get; set; }
        public string SlugLetter { get; set; }
        public DateTime StartedOn { get; set; } = Constant.BeginningOfTime;
        public DateTime CompletedOn { get; set; } = Constant.BeginningOfTime;
        public int PalletCount { get; set; }
        public string FirstCsn { get; set; }
        public string LastCsn { get; set; }
        public string TrailerNumber { get; set; }

        [LeftJoin("LoadItemArchive", "ID", "LoadArchiveID")]
        public List<LoadItemArchive> LoadItems { get; set; }

//         [NotMapped]
//         public string ShipDate => LoadDoneTimestamp.ToString("MM/dd/yyyy");
//         [NotMapped]
//         public string ShipTime => LoadDoneTimestamp.ToString("HH:mm:ss");
//         [NotMapped]
//         public int PickTimeMinutes
//         {
//             get
//             {
//                 if (FirstPalletTimestamp == Constant.BeginningOfTime
//                     || LastPalletTimestamp == Constant.BeginningOfTime
//                     || LastPalletTimestamp <= FirstPalletTimestamp)
//                 {
//                     return 0;
//                 }
//                 return (int)(LastPalletTimestamp - FirstPalletTimestamp).TotalMinutes;
//             }
//         }
//         [NotMapped]
//         public string FormattedPickTimeMinutes => PickTimeMinutes == 0 ? "" : $"{PickTimeMinutes}";
// 
//         [NotMapped]
//         public int SmallestRotationNumber
//         {
//             get
//             {
//                 IEnumerable<LoadBroadcastArchive> broadcasts = LoadItems.Select(l => l.Broadcast);
//                 return LoadItems
//                     .Where(l => l.Broadcast.RotationNumber > 0)
//                     .Select(l => l.Broadcast)
//                     .Min(b => b.RotationNumber);
//             }
//         }
// 
//         [NotMapped]
//         public int LargestRotationNumber
//         {
//             get
//             {
//                 IEnumerable<LoadBroadcastArchive> broadcasts = LoadItems.Select(l => l.Broadcast);
//                 return LoadItems
//                     .Select(l => l.Broadcast)
//                     .Max(b => b.RotationNumber);
//             }
//         }

        public static bool BuildLoadArchive(
            Slug slug,
            int loadNumber,
            DateTime startedOn,
            DateTime completedOn,
            string trailerNumber,
            out LoadArchive loadArchive,
            out string error)
        {
            _ = slug.Lock();
            try
            {
                loadArchive = new LoadArchive
                {
                    ArchivedOn = DateTime.Now,
                    LoadNumber = loadNumber,
                    SlugLetter = slug.SlugLetter.ToString(),
                    StartedOn = startedOn,
                    CompletedOn = completedOn,
                    PalletCount = slug.Count(l => l.Status == LoadItemStatus.Done),
                    FirstCsn = slug.SmallestCsnOnDoneLoad,
                    LastCsn = slug.LargestCsnOnDoneLoad,
                    TrailerNumber = trailerNumber,
                    LoadItems = new List<LoadItemArchive>()
                };

                IEnumerable<LoadItem> loadItems = slug
                    .Where(l => l.Status == LoadItemStatus.Done)
                    .OrderBy(l => l.Broadcast.Csn);
                foreach (LoadItem loadItem in loadItems)
                {
                    LoadItemArchive loadItemArchive = new LoadItemArchive
                    {
                        LoadIndex = loadItem.NodeIndex,
                        Status = loadItem.Status,
                        CraneNumber = loadItem.Crane,
                        PickedOn = loadItem.PickedOn
//                         InsertEmpty = loadItem.InsertEmpty,
                    };

                    BroadcastItem broadcastItem = loadItem.Broadcast;
                    LoadBroadcastArchive broadcast = new LoadBroadcastArchive
                    {
                        Status = broadcastItem.Status,
                        Rotation = broadcastItem.Sequence,
                        Csn = broadcastItem.Csn,
                        Vin = broadcastItem.Vin,
                        VehicleSku = broadcastItem.VehicleSku,
                        Sku = broadcastItem.Sku,
                        PickMode = broadcastItem.PickMode,
                        PickModeKey = broadcastItem.PickModeKey,
                        ReceivedOn = broadcastItem.ReceivedOn,
                        VehicleRowCount = broadcastItem.VehicleRowCount
                    };
                    loadItemArchive.Broadcast = broadcast;

                    PalletItem palletItem = loadItem.Pallet;
                    LoadPalletArchive pallet = new LoadPalletArchive
                    {
                        PalletID = palletItem.PalletID,
                        Status = palletItem.Status,
                        HoldCode = palletItem.HoldCode,
                        Sku = palletItem.Sku,
                        JobID = palletItem.JobID,
                        BuiltOn = palletItem.BuiltOn,
                        Comment = palletItem.Comment
                    };
                    loadItemArchive.Pallet = pallet;
                    loadArchive.LoadItems.Add(loadItemArchive);
                }
                error = string.Empty;
                return true;
            }
            catch (Exception x)
            {
                x.PublishSystemEvent("Build Load Archive");
                error = x.Message;
                loadArchive = null;
                return false;
            }
            finally
            {
                slug.Unlock();
            }
        }

        public static bool ArchiveLoadData(
            LoadArchive loadArchive,
            out string error)
        {
            try
            {
                loadArchive.ArchivedOn = DateTime.Now;
                using (IDbConnection connection = new SqlConnection(XConfiguration.GetConnectionString(Constant.ArchiveConnectionStringName)))
                {
                    // Explicit Open(): Dapper normally opens and closes the connection around
                    // each command, which would also drop the LOCK_TIMEOUT below (the pool
                    // resets it), and a transaction needs one connection held open from
                    // BeginTransaction to Commit.
                    connection.Open();
                    // Accept runs this with every collection lock held (LapShipping audit S3), so
                    // an insert blocked by another session's locks fails after this long, and the
                    // transaction rolls back, instead of waiting up to the 30 s command timeout
                    // while cranes and lines wait too.
                    _ = connection.Execute($"SET LOCK_TIMEOUT {Constant.ArchiveLockTimeoutMilliseconds};");
                    using (IDbTransaction transaction = connection.BeginTransaction())
                    {
                        // Accept archives before it sends the load to MES, so after a failed MES
                        // send the load is already archived, and the retried Accept must not
                        // archive it again. Load numbers are unique (NextLoadNumber).
                        if (connection.ExecuteScalar<int>(
                            "SELECT COUNT(*) FROM LoadArchive WHERE LoadNumber = @LoadNumber;",
                            new { loadArchive.LoadNumber },
                            transaction) > 0)
                        {
                            XSystemEvent.Publish(
                                "Archive Load Data",
                                XSystemEventLevel.Notification,
                                $"Load {loadArchive.LoadNumber} is already archived; not archived again.");
                            error = string.Empty;
                            return true;
                        }

                        // Not in using blocks: a repository's Dispose() disposes the connection
                        // it was given, which every repository here shares.
                        LoadArchiveRepository loadRepository = new LoadArchiveRepository(connection);
                        LoadItemArchiveRepository loadItemRepository = new LoadItemArchiveRepository(connection);
                        LoadBroadcastArchiveRepository broadcastRepository = new LoadBroadcastArchiveRepository(connection);
                        LoadPalletArchiveRepository palletRepository = new LoadPalletArchiveRepository(connection);

                        // Every Insert passes the transaction. Returning before Commit() rolls
                        // everything back when the transaction is disposed, so a failed Accept
                        // leaves no partial archive.
                        if (!loadRepository.Insert(loadArchive, transaction))
                        {
                            error = $"Failed to insert record into LoadArchive table for Load {loadArchive.LoadNumber}.";
                            return false;
                        }
                        foreach (LoadItemArchive loadItemArchive in loadArchive.LoadItems)
                        {
                            loadItemArchive.LoadArchiveID = loadArchive.ID;
                            if (!loadItemRepository.Insert(loadItemArchive, transaction))
                            {
                                error = $"Failed to insert record into LoadItemArchive table for CSN {loadItemArchive.Broadcast.Csn}.";
                                return false;
                            }
                            int loadItemArchiveID = loadItemArchive.ID;
                            LoadBroadcastArchive broadcastArchive = loadItemArchive.Broadcast;
                            broadcastArchive.LoadItemArchiveID = loadItemArchiveID;
                            if (!broadcastRepository.Insert(broadcastArchive, transaction))
                            {
                                error = $"Failed to insert record into LoadBroadArchive table for CSN {broadcastArchive.Csn}.";
                                return false;
                            }
                            LoadPalletArchive palletArchive = loadItemArchive.Pallet;
                            palletArchive.LoadItemArchiveID = loadItemArchiveID;
                            if (!palletRepository.Insert(palletArchive, transaction))
                            {
                                error = $"Failed to insert record into LoadPalletArchive table for Pallet {palletArchive.PalletID}.";
                                return false;
                            }
                        }

                        transaction.Commit();
                    }
                }
                error = string.Empty;
                return true;
            }
            catch (Exception x)
            {
                x.PublishSystemEvent("Archive Load Data");
                error = x.Message;
                return false;
            }
        }
    }
}
