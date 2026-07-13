// [TP2-PORT] 3D IO 뷰어 전용 페이지 (신규). 기존 2D PageDIO 는 그대로 두고 별도 페이지로 추가.
// - Dio3DViewer(WebView2) 를 Loaded 시 1회 지연 초기화(비용 회피).
// - 500ms DispatcherTimer 로 "진입한 어셈블리"의 signalKeys 에 대해 SRMIO 상태를 델타 push.
//   (개요 화면에서는 push 없음 — type3 PageDIO.Push3DViewerIoUpdates 와 동일 정책)
// - IO 매핑은 SrmIoSignalResolver(리플렉션) 로 signalKey → SRM_IO 필드 자동 연결.
#nullable disable
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using gcp_Wpf.Services;

namespace gcp_Wpf
{
    public partial class Page3DIO : Page
    {
        private readonly singletonClass gClass;
        private readonly DispatcherTimer _ioTimer;

        private string _currentAssyId;
        private HashSet<string> _assySignalKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, bool> _lastStates = new Dictionary<string, bool>();

        public Page3DIO()
        {
            InitializeComponent();

            gClass = singletonClass.Instance;

            viewer3d.AssyEntered += Viewer_AssyEntered;
            viewer3d.AssyExited += Viewer_AssyExited;
            viewer3d.MarkerClicked += Viewer_MarkerClicked;

            _ioTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _ioTimer.Tick += IoTimer_Tick;

            Loaded += Page3DIO_Loaded;
            Unloaded += Page3DIO_Unloaded;
        }

        private async void Page3DIO_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await viewer3d.InitializeViewerAsync();   // 멱등 — 최초 표시 시 1회만 실제 초기화
            }
            catch (Exception ex)
            {
                cIniAccess.SaveExLog(gClass.srmNum, "Page3DIO init: " + ex.Message);
            }

            _ioTimer.Start();
        }

        private void Page3DIO_Unloaded(object sender, RoutedEventArgs e)
        {
            // 페이지가 보이지 않을 때는 push 중단 (CPU 절약)
            _ioTimer.Stop();
        }

        private void IoTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                PushIoUpdates(forceAll: false);
            }
            catch (Exception ex)
            {
                cIniAccess.SaveExLog(gClass.srmNum, "Page3DIO IO tick: " + ex.Message);
            }
        }

        /// <summary>진입한 어셈블리의 signalKeys 에 대해 SRMIO 상태를 델타로 뷰어에 push.</summary>
        private void PushIoUpdates(bool forceAll)
        {
            if (string.IsNullOrEmpty(_currentAssyId) || _assySignalKeys.Count == 0) return;

            var states = SrmIoSignalResolver.BuildStates(gClass.srmNum, _assySignalKeys);
            var delta = new Dictionary<string, bool>();
            foreach (var kv in states)
            {
                if (forceAll || !_lastStates.TryGetValue(kv.Key, out bool prev) || prev != kv.Value)
                {
                    delta[kv.Key] = kv.Value;
                    _lastStates[kv.Key] = kv.Value;
                }
            }

            if (delta.Count > 0)
            {
                viewer3d.PostUpdateIo(_currentAssyId, delta);
            }
        }

        private void Viewer_AssyEntered(object sender, string assyId)
        {
            _currentAssyId = assyId;
            var catalog = Dio3DAssemblyCatalog.Load(gClass.srmNum);
            _assySignalKeys = catalog?.GetSignalKeys(assyId)
                ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _lastStates.Clear();
            PushIoUpdates(forceAll: true);
        }

        private void Viewer_AssyExited(object sender, EventArgs e)
        {
            _currentAssyId = null;
            _assySignalKeys.Clear();
            _lastStates.Clear();
        }

        private void Viewer_MarkerClicked(object sender, string signalKey)
        {
            // 이 페이지에는 2D 목록이 없으므로 3D 마커 하이라이트만 반영
            viewer3d.PostHighlightMarker(signalKey);
        }
    }
}
