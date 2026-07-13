// [TP2-PORT] 3D 뷰어 IO 피드 리졸버 (신규).
// assemblies.json / io_manifest 의 signalKey 를 TP2 SRM_IO 구조체의 동일 이름 bool 필드로
// 매핑해 singletonClass.Instance.str.SRMIO[srmNum].<field> 현재값을 읽는다.
// 리플렉션 필드맵은 1회만 구축·캐시. type3의 손코딩 monitorList 람다 테이블을 데이터 드리븐으로 대체.
//
// 드롭인 계약: TP2 매니페스트의 signalKey 를 SRM_IO 필드명(예 FCL1, GWL1, LDU)과 동일하게 지으면
// 자동 연결된다. 이름이 다르면 aliases(signalKey→field) 로 보정한다.
#nullable disable
using System;
using System.Collections.Generic;
using System.Reflection;

namespace gcp_Wpf.Services
{
  public static class SrmIoSignalResolver
  {
    private static Dictionary<string, FieldInfo> _fieldCache;
    private static readonly object _lock = new object();

    /// <summary>SRM_IO 스냅샷(박싱)에서 public bool 필드 → FieldInfo 맵을 1회 구축·캐시.</summary>
    private static Dictionary<string, FieldInfo> EnsureCache(object srmIoBox)
    {
      if (_fieldCache != null) return _fieldCache;
      lock (_lock)
      {
        if (_fieldCache != null) return _fieldCache;
        var map = new Dictionary<string, FieldInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (FieldInfo f in srmIoBox.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
          if (f.FieldType == typeof(bool) && !map.ContainsKey(f.Name))
          {
            map[f.Name] = f;
          }
        }
        _fieldCache = map;
      }
      return _fieldCache;
    }

    /// <summary>현재 선택 호기의 SRM_IO 스냅샷을 박싱해 반환 (없으면 null).</summary>
    private static object GetSrmIoBox(int srmNum)
    {
      var g = singletonClass.Instance;
      if (g == null) return null;
      var arr = g.str.SRMIO;
      if (arr == null || srmNum < 0 || srmNum >= arr.Length) return null;
      return arr[srmNum]; // 구조체 → 박싱된 스냅샷 복사본
    }

    private static string ResolveFieldName(string signalKey, IReadOnlyDictionary<string, string> aliases)
    {
      if (aliases != null && aliases.TryGetValue(signalKey, out string mapped) && !string.IsNullOrWhiteSpace(mapped))
      {
        return mapped;
      }
      return signalKey;
    }

    /// <summary>signalKey 하나의 현재 상태 조회. 매핑되는 필드가 없으면 false 반환값·리턴 false.</summary>
    public static bool TryGetState(int srmNum, string signalKey, out bool value,
        IReadOnlyDictionary<string, string> aliases = null)
    {
      value = false;
      if (string.IsNullOrWhiteSpace(signalKey)) return false;

      object box = GetSrmIoBox(srmNum);
      if (box == null) return false;

      var cache = EnsureCache(box);
      if (!cache.TryGetValue(ResolveFieldName(signalKey, aliases), out FieldInfo f)) return false;

      value = (bool)f.GetValue(box);
      return true;
    }

    /// <summary>signalKeys 중 해석 가능한 것만 {signalKey → bool} 로 반환.</summary>
    public static Dictionary<string, bool> BuildStates(int srmNum, IEnumerable<string> signalKeys,
        IReadOnlyDictionary<string, string> aliases = null)
    {
      var result = new Dictionary<string, bool>();
      if (signalKeys == null) return result;

      object box = GetSrmIoBox(srmNum);
      if (box == null) return result;

      var cache = EnsureCache(box);
      foreach (string key in signalKeys)
      {
        if (string.IsNullOrWhiteSpace(key)) continue;
        if (cache.TryGetValue(ResolveFieldName(key, aliases), out FieldInfo f))
        {
          result[key] = (bool)f.GetValue(box);
        }
      }
      return result;
    }

    /// <summary>signalKey 가 SRM_IO 필드로 해석 가능한지 (드롭인 검증용).</summary>
    public static bool CanResolve(int srmNum, string signalKey,
        IReadOnlyDictionary<string, string> aliases = null)
    {
      object box = GetSrmIoBox(srmNum);
      if (box == null || string.IsNullOrWhiteSpace(signalKey)) return false;
      return EnsureCache(box).ContainsKey(ResolveFieldName(signalKey, aliases));
    }
  }
}
