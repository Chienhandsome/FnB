using System;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật nhắc lặp âm báo khi còn đơn AppFood ở trạng thái Mới (docs/specs/hddt-appfood-kzpos §3.3, AC8).
    /// Thuần logic (không Timer, không WinForms, đồng hồ truyền vào làm tham số để kiểm thử chính xác):
    /// - intervalSeconds = 0: chỉ phát 1 lần khi số đơn Mới tăng lên (như P1/P2).
    /// - intervalSeconds > 0: phát ngay khi số đơn Mới tăng và phát lại sau mỗi intervalSeconds giây khi vẫn còn đơn Mới;
    ///   hết đơn Mới (count = 0) thì dừng ngay.
    /// </summary>
    public sealed class AppFoodNewOrderReminder
    {
        private int _lastNewCount = -1;
        private DateTime? _lastSoundAt;

        public bool HasPendingNew
        {
            get { return _lastNewCount > 0; }
        }

        public DateTime? LastSoundAt
        {
            get { return _lastSoundAt; }
        }

        public void Reset()
        {
            _lastNewCount = -1;
            _lastSoundAt = null;
        }

        /// <summary>Đánh dấu vừa phát âm báo đơn mới (vd poller vừa phát ngay khi có đơn về) để không phát đúp ở nhịp kế tiếp.</summary>
        public void MarkPlayed(int currentNewCount, DateTime now)
        {
            _lastNewCount = currentNewCount < 0 ? 0 : currentNewCount;
            _lastSoundAt = _lastNewCount > 0 ? (DateTime?)now : null;
        }

        /// <summary>Ghi nhận mốc số đơn Mới hiện tại mà không phát âm (vd lúc rời tab AppFood để đơn mới đến sau đó vẫn báo ngay).</summary>
        public void SyncBaseline(int currentNewCount, DateTime now)
        {
            _lastNewCount = currentNewCount < 0 ? 0 : currentNewCount;
            _lastSoundAt = _lastNewCount > 0 ? (DateTime?)now : null;
        }

        /// <summary>Kiểm tra tại thời điểm <paramref name="now"/> có cần phát âm báo hay không.</summary>
        public bool ShouldPlay(int currentNewCount, DateTime now, bool soundEnabled, int remindIntervalSeconds)
        {
            if (currentNewCount < 0)
                currentNewCount = 0;

            if (!soundEnabled)
            {
                _lastNewCount = currentNewCount;
                if (currentNewCount == 0)
                    _lastSoundAt = null;
                return false;
            }

            if (currentNewCount == 0)
            {
                _lastNewCount = 0;
                _lastSoundAt = null;
                return false;
            }

            // Lần quan sát đầu tiên sau khi mở màn: ghi mốc để không kêu bất ngờ ngay lúc dựng màn,
            // nhưng nếu bật nhắc lặp (>0) sẽ bắt đầu đếm chu kỳ từ thời điểm này.
            if (_lastNewCount < 0)
            {
                _lastNewCount = currentNewCount;
                _lastSoundAt = now;
                return false;
            }

            // Có đơn Mới tăng thêm -> phát ngay và đặt lại mốc chu kỳ.
            if (currentNewCount > _lastNewCount)
            {
                _lastNewCount = currentNewCount;
                _lastSoundAt = now;
                return true;
            }

            _lastNewCount = currentNewCount;
            if (remindIntervalSeconds <= 0)
                return false;

            if (!_lastSoundAt.HasValue)
            {
                _lastSoundAt = now;
                return false;
            }

            if ((now - _lastSoundAt.Value).TotalSeconds >= remindIntervalSeconds)
            {
                _lastSoundAt = now;
                return true;
            }

            return false;
        }
    }
}
