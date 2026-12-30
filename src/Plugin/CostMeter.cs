using System;
using System.Diagnostics;
using BepInEx.Logging;

namespace VikingCoach
{
    /// <summary>
    /// Đo phần thời gian mod chiếm trong mỗi khung hình và ghi đúng một dòng vào log BepInEx sau hai phút chơi.
    /// Nhờ dòng này mà khi ai đó báo tụt FPS thì biết ngay có phải do mod không.
    /// </summary>
    public sealed class CostMeter
    {
        const float ReportAfter = 120;
        readonly ManualLogSource _log;
        readonly Stopwatch _watch = new Stopwatch();
        double _update, _updateMax, _draw, _drawMax;
        int _updates, _draws;
        float _since = -1;
        bool _done;

        public CostMeter(ManualLogSource log) { _log = log; }

        public void Begin() { if (!_done) _watch.Restart(); }

        public void EndUpdate(bool inWorld, float now)
        {
            if (_done || !inWorld) return;
            var ms = _watch.Elapsed.TotalMilliseconds;
            if (_since < 0) _since = now;
            _update += ms; _updateMax = Math.Max(_updateMax, ms); _updates++;
            if (now - _since < ReportAfter) return;
            _done = true;
            _log.LogInfo(FormattableString.Invariant($"Cost per frame over {ReportAfter:0} s: reading {_update / _updates:0.00} ms (max {_updateMax:0.0}), drawing {_draw / Math.Max(1, _draws):0.00} ms (max {_drawMax:0.0}), {_updates / (now - _since):0} FPS."));
        }

        public void EndDraw(bool paint)
        {
            if (_done || !paint) return;
            var ms = _watch.Elapsed.TotalMilliseconds;
            _draw += ms; _drawMax = Math.Max(_drawMax, ms); _draws++;
        }
    }
}
