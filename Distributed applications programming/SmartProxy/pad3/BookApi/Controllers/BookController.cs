using BookApi.Repositories;
using BookApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Util.Models;

namespace BookApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookController : ControllerBase
    {
        private readonly IDbRepository<Book> _bookRepository;
        private readonly ISyncService<Book> _bookSyncService;

        public BookController(IDbRepository<Book> bookRepository, ISyncService<Book> bookSyncService)
        {
            _bookRepository = bookRepository;
            _bookSyncService = bookSyncService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Book>>> GetAllBooks()
        {
            var records = await _bookRepository.GetAllRecordsCollection1();
            var records2 = await _bookRepository.GetAllRecordsCollection2();

            if (!records.Any())
            {
                if (records2.Any())
                {
                    return StatusCode(StatusCodes.Status200OK, records2.ToList());
                }
            }

            return StatusCode(StatusCodes.Status200OK, records.ToList());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Book>> GetBookById(Guid id)
        {
            var result = await _bookRepository.GetRecordByIdCollection1(id);

            if (result == null)
            {
                var result2 = await _bookRepository.GetRecordByIdCollection2(id);

                if (result2 == null)
                {
                    return StatusCode(StatusCodes.Status404NotFound);
                }

                return Ok(result2);
            }

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Book book)
        {
            if (book.Id == Guid.Empty)
            {
                book.Id = Guid.NewGuid();
            }

            book.LastChangedAt = DateTime.Now;

            bool db1Available = await _bookRepository.CheckConnectivity(true);
            bool db2Available = await _bookRepository.CheckConnectivity(false);

            if (!db1Available && !db2Available)
            {
                return Ok(null);
            }

            if (db1Available && db2Available)
            {
                var db1Result = await _bookRepository.InsertRecordCollection1(book);
                var db2Result = await _bookRepository.InsertRecordCollection2(book);
                _bookSyncService.Upsert(book);
                return Ok(db1Result);
            }

            if (db1Available)
            {
                var result = await _bookRepository.InsertRecordCollection1(book);
                _bookSyncService.Upsert(book);
                return Ok(result);
            }

            // Doar DB2 disponibilă
            var backupResult = await _bookRepository.InsertRecordCollection2(book);
            _bookSyncService.Upsert(book);
            return Ok(backupResult);
        }

        [HttpPut]
        public async Task<IActionResult> Upsert(Book book)
        {
            if (book.Id == Guid.Empty)
            {
                book.Id = Guid.NewGuid();
            }

            book.LastChangedAt = DateTime.Now;

            bool db1Available = await _bookRepository.CheckConnectivity(true);
            bool db2Available = await _bookRepository.CheckConnectivity(false);

            if (!db1Available && !db2Available)
            {
                return Ok(null);
            }

            if (db1Available && db2Available)
            {
                await _bookRepository.UpsertRecordCollection1(book);
                await _bookRepository.UpsertRecordCollection2(book);
                _bookSyncService.Upsert(book);
                return Ok(book);
            }

            if (db1Available)
            {
                await _bookRepository.UpsertRecordCollection1(book);
                _bookSyncService.Upsert(book);
                return Ok(book);
            }

            // Doar DB2 disponibilă
            await _bookRepository.UpsertRecordCollection2(book);
            _bookSyncService.Upsert(book);
            return Ok(book);
        }

        [HttpPut("sync{book}")]
        public async Task<IActionResult> UpsertSync(Book book)
        {
            if (book.Id == Guid.Empty)
            {
                book.Id = Guid.NewGuid();
            }

            book.LastChangedAt = DateTime.Now;

            bool db1Available = await _bookRepository.CheckConnectivity(true);
            bool db2Available = await _bookRepository.CheckConnectivity(false);

            var existingBook = await _bookRepository.GetRecordByIdCollection2(book.Id);

            if (existingBook == null)
            {
                if (!db1Available && !db2Available)
                {
                    // Nu putem upserta nicăieri
                    return Ok(book);
                }

                if (db1Available && db2Available)
                {
                    await _bookRepository.UpsertRecordCollection1(book);
                    await _bookRepository.UpsertRecordCollection2(book);
                    _bookSyncService.Upsert(book);
                    return Ok(book);
                }

                if (db1Available)
                {
                    await _bookRepository.UpsertRecordCollection1(book);
                    _bookSyncService.Upsert(book);
                    return Ok(book);
                }

                // Doar DB2 disponibilă
                await _bookRepository.UpsertRecordCollection2(book);
                _bookSyncService.Upsert(book);
                return Ok(book);
            }

            // Dacă există deja în DB2, nu facem nimic (logica inițială)
            return Ok(book);
        }

        [HttpDelete("sync{id}")]
        public IActionResult Delete(Guid id)
        {
            var book = _bookRepository.GetRecordByIdCollection2(id).Result;

            if (book == null)
            {
                return BadRequest("Movie does not exist!");
            }

            _bookRepository.DeleteRecordCollection2(id).Wait();

            return Ok($"Deleted {id}");
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Upsert(Guid id, Book book)
        {
            if (id == Guid.Empty || id != book.Id)
            {
                return BadRequest("Invalid ID!");
            }

            if (book.Id == Guid.Empty)
            {
                book.Id = Guid.NewGuid();
            }

            book.LastChangedAt = DateTime.Now;

            bool db1Available = await _bookRepository.CheckConnectivity(true);
            bool db2Available = await _bookRepository.CheckConnectivity(false);

            if (!db1Available && !db2Available)
            {
                return Ok(null);
            }

            if (db1Available && db2Available)
            {
                await _bookRepository.UpsertRecordCollection1(book);
                await _bookRepository.UpsertRecordCollection2(book);
                _bookSyncService.Upsert(book);
                return Ok(book);
            }

            if (db1Available)
            {
                await _bookRepository.UpsertRecordCollection1(book);
                _bookSyncService.Upsert(book);
                return Ok(book);
            }

            // Doar DB2 disponibilă
            await _bookRepository.UpsertRecordCollection2(book);
            _bookSyncService.Upsert(book);
            return Ok(book);
        }

        [HttpDelete("{id}")]
        public IActionResult DeleteSync(Guid id)
        {
            var existingBook = _bookRepository.GetRecordByIdCollection2(id).Result;

            if (existingBook != null)
            {
                _bookRepository.DeleteRecordCollection2(id).Wait();
            }

            return Ok(id);
        }
    }
}
