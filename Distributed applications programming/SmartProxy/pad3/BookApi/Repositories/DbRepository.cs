using BookApi.Settings;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Util.Models;

namespace BookApi.Repositories
{
    public class DbRepository<T> : IDbRepository<T> where T : DbDocument
    {
        private readonly IMongoDatabase _db;
        private readonly IMongoDatabase _db2;

        private readonly IMongoCollection<T> _collection;
        private readonly IMongoCollection<T> _collection2;
        private readonly IMemoryCache _cache;

        private readonly string _collectionName;
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(5);

        public DbRepository(IDbSettings db, IDbSettings2 db2, IMemoryCache cache)
        {
            _db = new MongoClient(db.ConnectionString).GetDatabase(db.DatabaseName);
            _db2 = new MongoClient(db2.ConnectionString2).GetDatabase(db2.DatabaseName2);

            _collectionName = typeof(T).Name.ToLower();
            _collection = _db.GetCollection<T>(_collectionName);
            _collection2 = _db2.GetCollection<T>(_collectionName);
            _cache = cache;
        }

        public string GetAllCacheKeyForCollection1() => $"{_collectionName}:all:col1";
        public string GetAllCacheKeyForCollection2() => $"{_collectionName}:all:col2";
        public string GetItemCacheKeyForCollection1(Guid id) => $"{_collectionName}:col1:{id}";
        public string GetItemCacheKeyForCollection2(Guid id) => $"{_collectionName}:col2:{id}";

        public async Task<bool> CheckConnectivity(bool usePrimary = true)
        {
            try
            {
                var databaseToCheck = usePrimary ? _db : _db2;
                var command = new BsonDocument("ping", 1);
                var result = await databaseToCheck.RunCommandAsync<BsonDocument>(command);
                return result != null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Database connectivity check failed: {ex.Message}");
                return false;
            }
        }

        public async Task DeleteRecordCollection1(Guid id)
        {
            await _collection.FindOneAndDeleteAsync(x => x.Id == id);
            _cache.Remove(GetItemCacheKeyForCollection1(id));

            var allKey = GetAllCacheKeyForCollection1();
            if (_cache.TryGetValue(allKey, out List<T> allRecords))
            {
                allRecords.RemoveAll(r => r.Id == id);
                _cache.Set(allKey, allRecords, _cacheExpiration);
            }
        }

        public async Task DeleteRecordCollection2(Guid id)
        {
            await _collection2.FindOneAndDeleteAsync(x => x.Id == id);
            _cache.Remove(GetItemCacheKeyForCollection2(id));

            var allKey = GetAllCacheKeyForCollection2();
            if (_cache.TryGetValue(allKey, out List<T> allRecords))
            {
                allRecords.RemoveAll(r => r.Id == id);
                _cache.Set(allKey, allRecords, _cacheExpiration);
            }
        }

        public async Task<IEnumerable<T>> GetAllRecordsCollection1()
        {
            // 1) Tenta DB1
            bool db1Available = await CheckConnectivity(true);
            if (db1Available)
            {
                var records = await _collection.Find(new BsonDocument()).ToListAsync();
                if (records.Count > 0)
                {
                    Console.WriteLine("Date preluate din DB1 (Collection1).");
                    UpdateCacheAllCollection1(records);
                    return records;
                }
                else
                {
                    Console.WriteLine("DB1 disponibilă dar fără date (Collection1), se trece la DB2.");
                }
            }
            else
            {
                Console.WriteLine("DB1 indisponibilă (Collection1), se trece la DB2.");
            }

            // 2) Tenta DB2
            bool db2Available = await CheckConnectivity(false);
            if (db2Available)
            {
                var records = await _collection2.Find(new BsonDocument()).ToListAsync();
                if (records.Count > 0)
                {
                    Console.WriteLine("Date preluate din DB2 (Collection1).");
                    UpdateCacheAllCollection1(records);
                    return records;
                }
                else
                {
                    Console.WriteLine("DB2 disponibilă dar fără date (Collection1), se trece la cache.");
                }
            }
            else
            {
                Console.WriteLine("DB2 indisponibilă (Collection1), se trece la cache.");
            }

            // 3) Fallback cache
            var cacheKey = GetAllCacheKeyForCollection1();
            if (_cache.TryGetValue(cacheKey, out IEnumerable<T> cachedRecords))
            {
                Console.WriteLine("Date preluate din cache (Collection1).");
                return cachedRecords;
            }

            Console.WriteLine("Nicio sursă nu are date (Collection1).");
            return Enumerable.Empty<T>();
        }

        public async Task<IEnumerable<T>> GetAllRecordsCollection2()
        {
            // 1) Tenta DB1
            bool db1Available = await CheckConnectivity(true);
            if (db1Available)
            {
                var records = await _collection.Find(new BsonDocument()).ToListAsync();
                if (records.Count > 0)
                {
                    Console.WriteLine("Date preluate din DB1 (Collection2).");
                    UpdateCacheAllCollection2(records);
                    return records;
                }
                else
                {
                    Console.WriteLine("DB1 disponibilă dar fără date (Collection2), se trece la DB2.");
                }
            }
            else
            {
                Console.WriteLine("DB1 indisponibilă (Collection2), se trece la DB2.");
            }

            // 2) Tenta DB2
            bool db2Available = await CheckConnectivity(false);
            if (db2Available)
            {
                var records = await _collection2.Find(new BsonDocument()).ToListAsync();
                if (records.Count > 0)
                {
                    Console.WriteLine("Date preluate din DB2 (Collection2).");
                    UpdateCacheAllCollection2(records);
                    return records;
                }
                else
                {
                    Console.WriteLine("DB2 disponibilă dar fără date (Collection2), se trece la cache.");
                }
            }
            else
            {
                Console.WriteLine("DB2 indisponibilă (Collection2), se trece la cache.");
            }

            // 3) Fallback cache
            var cacheKey = GetAllCacheKeyForCollection2();
            if (_cache.TryGetValue(cacheKey, out IEnumerable<T> cachedRecords))
            {
                Console.WriteLine("Date preluate din cache (Collection2).");
                return cachedRecords;
            }

            Console.WriteLine("Nicio sursă nu are date (Collection2).");
            return Enumerable.Empty<T>();
        }

        public async Task<T> GetRecordByIdCollection1(Guid id)
        {
            // 1) Tenta DB1
            bool db1Available = await CheckConnectivity(true);
            if (db1Available)
            {
                var record = await _collection.Find(doc => doc.Id == id).FirstOrDefaultAsync();
                if (record != null)
                {
                    Console.WriteLine($"Date preluate din DB1 (Collection1, ID: {id}).");
                    _cache.Set(GetItemCacheKeyForCollection1(id), record, _cacheExpiration);
                    return record;
                }
                else
                {
                    Console.WriteLine($"ID: {id} nu există în DB1 (Collection1), se trece la DB2.");
                }
            }
            else
            {
                Console.WriteLine($"DB1 indisponibilă (Collection1, ID: {id}), se trece la DB2.");
            }

            // 2) Tenta DB2
            bool db2Available = await CheckConnectivity(false);
            if (db2Available)
            {
                var record = await _collection2.Find(doc => doc.Id == id).FirstOrDefaultAsync();
                if (record != null)
                {
                    Console.WriteLine($"Date preluate din DB2 (Collection1, ID: {id}).");
                    _cache.Set(GetItemCacheKeyForCollection1(id), record, _cacheExpiration);
                    return record;
                }
                else
                {
                    Console.WriteLine($"ID: {id} nu există în DB2 (Collection1), se trece la cache.");
                }
            }
            else
            {
                Console.WriteLine($"DB2 indisponibilă (Collection1, ID: {id}), se trece la cache.");
            }

            // 3) Fallback cache
            var cacheKey = GetItemCacheKeyForCollection1(id);
            if (_cache.TryGetValue(cacheKey, out T cachedRecord))
            {
                Console.WriteLine($"Date preluate din cache (Collection1, ID: {id}).");
                return cachedRecord;
            }

            Console.WriteLine($"Nicio sursă nu are date pentru ID: {id} (Collection1).");
            return null;
        }

        public async Task<T> GetRecordByIdCollection2(Guid id)
        {
            // 1) Tenta DB1
            bool db1Available = await CheckConnectivity(true);
            if (db1Available)
            {
                var record = await _collection.Find(doc => doc.Id == id).FirstOrDefaultAsync();
                if (record != null)
                {
                    Console.WriteLine($"Date preluate din DB1 (Collection2, ID: {id}).");
                    _cache.Set(GetItemCacheKeyForCollection2(id), record, _cacheExpiration);
                    return record;
                }
                else
                {
                    Console.WriteLine($"ID: {id} nu există în DB1 (Collection2), se trece la DB2.");
                }
            }
            else
            {
                Console.WriteLine($"DB1 indisponibilă (Collection2, ID: {id}), se trece la DB2.");
            }

            // 2) Tenta DB2
            bool db2Available = await CheckConnectivity(false);
            if (db2Available)
            {
                var record = await _collection2.Find(doc => doc.Id == id).FirstOrDefaultAsync();
                if (record != null)
                {
                    Console.WriteLine($"Date preluate din DB2 (Collection2, ID: {id}).");
                    _cache.Set(GetItemCacheKeyForCollection2(id), record, _cacheExpiration);
                    return record;
                }
                else
                {
                    Console.WriteLine($"ID: {id} nu există în DB2 (Collection2), se trece la cache.");
                }
            }
            else
            {
                Console.WriteLine($"DB2 indisponibilă (Collection2, ID: {id}), se trece la cache.");
            }

            // 3) Fallback cache
            var cacheKey = GetItemCacheKeyForCollection2(id);
            if (_cache.TryGetValue(cacheKey, out T cachedRecord))
            {
                Console.WriteLine($"Date preluate din cache (Collection2, ID: {id}).");
                return cachedRecord;
            }

            Console.WriteLine($"Nicio sursă nu are date pentru ID: {id} (Collection2).");
            return null;
        }

        public async Task<T> InsertRecordCollection1(T record)
        {
            await _collection.InsertOneAsync(record);
            if (await CheckConnectivity(false))
            {
                await _collection2.InsertOneAsync(record);
            }

            _cache.Set(GetItemCacheKeyForCollection1(record.Id), record, _cacheExpiration);

            var allKey = GetAllCacheKeyForCollection1();
            if (_cache.TryGetValue(allKey, out List<T> allRecords))
            {
                allRecords.Add(record);
                _cache.Set(allKey, allRecords, _cacheExpiration);
            }
            else
            {
                _cache.Set(allKey, new List<T> { record }, _cacheExpiration);
            }

            return record;
        }

        public async Task<T> InsertRecordCollection2(T record)
        {
            await _collection2.InsertOneAsync(record);
            if (await CheckConnectivity(true))
            {
                await _collection.InsertOneAsync(record);
            }

            _cache.Set(GetItemCacheKeyForCollection2(record.Id), record, _cacheExpiration);

            var allKey = GetAllCacheKeyForCollection2();
            if (_cache.TryGetValue(allKey, out List<T> allRecords))
            {
                allRecords.Add(record);
                _cache.Set(allKey, allRecords, _cacheExpiration);
            }
            else
            {
                _cache.Set(allKey, new List<T> { record }, _cacheExpiration);
            }

            return record;
        }

        public async Task UpsertRecordCollection1(T record)
        {
            await _collection.ReplaceOneAsync(doc => doc.Id == record.Id, record,
                new ReplaceOptions() { IsUpsert = true });

            if (await CheckConnectivity(false))
            {
                await _collection2.ReplaceOneAsync(doc => doc.Id == record.Id, record,
                    new ReplaceOptions() { IsUpsert = true });
            }

            _cache.Set(GetItemCacheKeyForCollection1(record.Id), record, _cacheExpiration);

            var allKey = GetAllCacheKeyForCollection1();
            if (_cache.TryGetValue(allKey, out List<T> allRecords))
            {
                allRecords.RemoveAll(r => r.Id == record.Id);
                allRecords.Add(record);
                _cache.Set(allKey, allRecords, _cacheExpiration);
            }
            else
            {
                _cache.Set(allKey, new List<T> { record }, _cacheExpiration);
            }
        }

        public async Task UpsertRecordCollection2(T record)
        {
            await _collection2.ReplaceOneAsync(doc => doc.Id == record.Id, record,
                new ReplaceOptions() { IsUpsert = true });

            if (await CheckConnectivity(true))
            {
                await _collection.ReplaceOneAsync(doc => doc.Id == record.Id, record,
                    new ReplaceOptions() { IsUpsert = true });
            }

            _cache.Set(GetItemCacheKeyForCollection2(record.Id), record, _cacheExpiration);

            var allKey = GetAllCacheKeyForCollection2();
            if (_cache.TryGetValue(allKey, out List<T> allRecords))
            {
                allRecords.RemoveAll(r => r.Id == record.Id);
                allRecords.Add(record);
                _cache.Set(allKey, allRecords, _cacheExpiration);
            }
            else
            {
                _cache.Set(allKey, new List<T> { record }, _cacheExpiration);
            }
        }

        private void UpdateCacheAllCollection1(List<T> records)
        {
            var allKey = GetAllCacheKeyForCollection1();
            _cache.Set(allKey, records, _cacheExpiration);
            // Actualizare item-level cache nu este strict necesar aici, deoarece este deja făcut în get.
        }

        private void UpdateCacheAllCollection2(List<T> records)
        {
            var allKey = GetAllCacheKeyForCollection2();
            _cache.Set(allKey, records, _cacheExpiration);
        }
    }
}
