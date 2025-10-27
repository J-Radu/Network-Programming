using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Util.Models;

namespace BookApi.Repositories
{
    public interface IDbRepository<T> where T : DbDocument
    {
        Task<IEnumerable<T>> GetAllRecordsCollection1();
        Task<IEnumerable<T>> GetAllRecordsCollection2();

        Task<T> InsertRecordCollection1(T record);
        Task<T> InsertRecordCollection2(T record);
        Task<T> GetRecordByIdCollection1(Guid id);
        Task<T> GetRecordByIdCollection2(Guid id);
        public Task<bool> CheckConnectivity(bool usePrimary = true);
        
        public string GetAllCacheKeyForCollection1();
        public string GetAllCacheKeyForCollection2();
        public string GetItemCacheKeyForCollection1(Guid id);
        public string GetItemCacheKeyForCollection2(Guid id);
        //daca nu avem asa record, il cream. daca exista il actualizam
        Task UpsertRecordCollection1(T record);
        Task UpsertRecordCollection2(T record);

        Task DeleteRecordCollection1(Guid id);
        Task DeleteRecordCollection2(Guid id);

    }
}
