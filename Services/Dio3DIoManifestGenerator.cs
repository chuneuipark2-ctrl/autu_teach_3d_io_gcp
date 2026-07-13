// [TP2-PORT] 런타임 전용 이식판. 원본은 STP 변경 감지 시 node(tools/stp-io-manifest.mjs)로
// io_manifest.json 을 현장 재생성했으나, TP2는 매니페스트를 오프라인에서 사전 제작해 배포하는
// "드롭인" 방식이라 런타임 node 의존이 필요 없다. 뷰어는 io_manifest.json 을 직접 읽어 표시한다.
// → EnsureIoManifestFromStp 는 no-op 스텁. (매니페스트 생성은 별도 오프라인 도구로 수행)
#nullable disable

namespace gcp_Wpf.Services
{
  /// <summary>
  /// io_manifest.json 재생성 진입점 — TP2 런타임에서는 no-op (사전 제작 매니페스트 배포).
  /// </summary>
  public static class Dio3DIoManifestGenerator
  {
    /// <summary>런타임 no-op. 매니페스트는 오프라인 제작·배포한다.</summary>
    public static void EnsureIoManifestFromStp(int srmNum)
    {
      // no-op: TP2는 prebuilt io_manifest.json 을 그대로 사용한다.
    }
  }
}
