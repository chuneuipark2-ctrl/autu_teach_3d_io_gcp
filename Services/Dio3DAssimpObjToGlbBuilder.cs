// [TP2-PORT] type3(KEMCO)에서 이식하되 빌드타임 Assimp 변환 경로는 제외.
// 런타임 뷰어가 쓰는 것은 prebuilt GLB 용량 타당성 검사(IsPlausibleDisplayGlb)뿐이라
// 그 정적 메서드만 남기고 AssimpNet 의존(Convert/glTF2 export/node pack)을 전부 제거했다.
// → TP2는 신규 NuGet(AssimpNet) 없이 동작. STP→GLB 오프라인 변환은 별도 도구로 수행.
#nullable disable
using System.IO;

namespace gcp_Wpf.Services
{
  /// <summary>
  /// 형체 GLB 용량 타당성 검사 (런타임 전용). 원본의 Solid Edge OBJ→GLB 변환은 이식 제외.
  /// </summary>
  public static class Dio3DAssimpObjToGlbBuilder
  {
    private const long MinGlbBytes = 1024;

    public static bool IsPlausibleDisplayGlb(string objPath, string glbPath)
    {
      if (string.IsNullOrEmpty(glbPath) || !File.Exists(glbPath))
      {
        return false;
      }

      long glbBytes = new FileInfo(glbPath).Length;
      if (glbBytes < MinGlbBytes)
      {
        return false;
      }

      if (string.IsNullOrEmpty(objPath) || !File.Exists(objPath))
      {
        return true;
      }

      long objBytes = new FileInfo(objPath).Length;
      if (objBytes > 30 * 1024 * 1024 && glbBytes < 5 * 1024 * 1024)
      {
        return false;
      }

      if (objBytes > 10 * 1024 * 1024 && glbBytes < 2 * 1024 * 1024)
      {
        return false;
      }

      return true;
    }
  }
}
