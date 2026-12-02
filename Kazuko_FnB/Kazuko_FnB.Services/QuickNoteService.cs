using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Điều phối thao tác đọc/tạo/lưu/xóa ghi chú cá nhân theo người dùng đăng nhập (Q1, Q2, Q4, Q6).
    /// </summary>
    public sealed class QuickNoteService
    {
        private readonly QuickNoteRepository _repository;

        public QuickNoteService(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Thiếu đường dẫn cơ sở dữ liệu.", "databasePath");
            _repository = new QuickNoteRepository(databasePath);
        }

        public int Count(string userId)
        {
            return _repository.Count(userId);
        }

        public QuickNoteRecord LoadAt(string userId, int zeroBasedIndex)
        {
            return _repository.LoadByIndex(userId, zeroBasedIndex);
        }

        public QuickNoteRecord LoadById(string id)
        {
            return _repository.LoadById(id);
        }

        public List<QuickNoteRecord> LoadAll(string userId)
        {
            return _repository.LoadAll(userId);
        }

        /// <summary>
        /// Mở ghi chú ban đầu cho người dùng: nếu chưa có ghi chú nào thì tạo đúng một ghi chú rỗng (1/1);
        /// đã có thì đọc ghi chú đầu tiên theo TIMECREATED tăng dần và không tạo thêm.
        /// </summary>
        public QuickNoteRecord OpenInitial(string userId, byte[] emptyRtfBytes, out int totalCount)
        {
            totalCount = _repository.Count(userId);
            if (totalCount == 0)
            {
                QuickNoteRecord created = _repository.Create(userId, emptyRtfBytes);
                totalCount = 1;
                return created;
            }
            return _repository.LoadByIndex(userId, 0);
        }

        public QuickNoteRecord Create(string userId, byte[] rtfBytes)
        {
            return _repository.Create(userId, rtfBytes);
        }

        public bool Save(string id, byte[] rtfBytes, string userId)
        {
            return _repository.Update(id, rtfBytes, userId);
        }

        public bool Delete(string id)
        {
            return _repository.Delete(id);
        }
    }
}
