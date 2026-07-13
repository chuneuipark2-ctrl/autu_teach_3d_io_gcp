using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace gcp_Wpf.commClass
{
    /// <summary>
    /// 오토티칭 결과를 SRM별 로컬 SQLite 파일(SRM{N}/Teaching/teaching.db)에 적재.
    /// 엑셀/CSV 저장과 '병행'하는 보조 저장소 — 호출부(SaveResults)가 예외를 삼켜
    /// DB 실패가 티칭/엑셀 저장을 절대 막지 않는다. 서버·설치 불필요(네이티브 SQLite 자체 포함).
    /// 스키마: teaching_run(런 헤더 1건) 1:N teaching_cell(셀 상세). 최초 저장 시 자동 생성.
    /// </summary>
    public static class TeachingDb
    {
        public sealed class RunHeader
        {
            public int SrmNum;
            public string? Camera;
            public DateTime? StartedAt;    // 결과들의 최소 캡처시각
            public DateTime? FinishedAt;   // 결과들의 최대 캡처시각
            public int CellTotal;
            public int OkCnt;
            public int FailCnt;
            public string? ExcelPath;      // 같은 런의 xlsx/csv 경로(있으면)
        }

        public sealed class CellRow
        {
            public string? Cell;
            public int Row, Bay, Level;
            public int ParamBay, ParamLev;   // 기존 티칭값
            public int MeasBay, MeasLev;     // 측정값(추론 실패 축은 기존값 폴백 — 엑셀과 동일 규칙)
            public int BayDiff, LevDiff;
            public bool HasPos;              // 위치값 유효(캡처 성공). false면 측정/편차를 NULL로 기록.
            public string? Status;           // OK / FAIL-X / FAIL-Z / FAIL-CAPTURE / FAIL-MOVE / FAIL
            public string? FailStep;
            public bool Cargo;
            public DateTime? CapturedAt;     // 이 베이 캡처 시각(셀별)
            public string? RawPath;
            public string? CalPath;
        }

        private static string ConnStr(string dbPath)
            => new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();

        private static void EnsureSchema(SqliteConnection conn)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS teaching_run (
  run_id      INTEGER PRIMARY KEY AUTOINCREMENT,
  srm_num     INTEGER,
  camera      TEXT,
  started_at  TEXT,
  finished_at TEXT,
  cell_total  INTEGER,
  ok_cnt      INTEGER,
  fail_cnt    INTEGER,
  excel_path  TEXT
);
CREATE TABLE IF NOT EXISTS teaching_cell (
  id          INTEGER PRIMARY KEY AUTOINCREMENT,
  run_id      INTEGER NOT NULL,
  cell        TEXT,
  row_no      INTEGER,
  bay_no      INTEGER,
  level_no    INTEGER,
  param_bay   INTEGER,
  param_lev   INTEGER,
  meas_bay    INTEGER,
  meas_lev    INTEGER,
  bay_diff    INTEGER,
  lev_diff    INTEGER,
  status      TEXT,
  fail_step   TEXT,
  cargo       INTEGER,
  captured_at TEXT,
  raw_path    TEXT,
  cal_path    TEXT
);
CREATE INDEX IF NOT EXISTS ix_cell_run ON teaching_cell(run_id);
CREATE INDEX IF NOT EXISTS ix_cell_key ON teaching_cell(cell);
";
            cmd.ExecuteNonQuery();
        }

        /// <summary>런 1건 + 셀 N건을 한 트랜잭션으로 저장. 반환값 = 생성된 run_id.</summary>
        public static long InsertRun(string dbPath, RunHeader run, IReadOnlyList<CellRow> cells)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
            using var conn = new SqliteConnection(ConnStr(dbPath));
            conn.Open();
            EnsureSchema(conn);
            using var tx = conn.BeginTransaction();

            long runId;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO teaching_run (srm_num,camera,started_at,finished_at,cell_total,ok_cnt,fail_cnt,excel_path)
VALUES ($srm,$cam,$st,$ft,$tot,$ok,$fail,$xl);
SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$srm", run.SrmNum);
                cmd.Parameters.AddWithValue("$cam", (object?)run.Camera ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$st", Iso(run.StartedAt));
                cmd.Parameters.AddWithValue("$ft", Iso(run.FinishedAt));
                cmd.Parameters.AddWithValue("$tot", run.CellTotal);
                cmd.Parameters.AddWithValue("$ok", run.OkCnt);
                cmd.Parameters.AddWithValue("$fail", run.FailCnt);
                cmd.Parameters.AddWithValue("$xl", (object?)run.ExcelPath ?? DBNull.Value);
                runId = Convert.ToInt64(cmd.ExecuteScalar());
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO teaching_cell
 (run_id,cell,row_no,bay_no,level_no,param_bay,param_lev,meas_bay,meas_lev,bay_diff,lev_diff,status,fail_step,cargo,captured_at,raw_path,cal_path)
VALUES ($run,$cell,$row,$bay,$lev,$pb,$pl,$mb,$ml,$bd,$ld,$status,$fs,$cargo,$cap,$raw,$cal);";
                // 파라미터를 한 번 만들고 셀마다 값만 교체(반복 준비 비용 절감).
                var pRun   = cmd.Parameters.Add("$run", SqliteType.Integer);
                var pCell  = cmd.Parameters.Add("$cell", SqliteType.Text);
                var pRow   = cmd.Parameters.Add("$row", SqliteType.Integer);
                var pBay   = cmd.Parameters.Add("$bay", SqliteType.Integer);
                var pLev   = cmd.Parameters.Add("$lev", SqliteType.Integer);
                var pPb    = cmd.Parameters.Add("$pb", SqliteType.Integer);
                var pPl    = cmd.Parameters.Add("$pl", SqliteType.Integer);
                var pMb    = cmd.Parameters.Add("$mb", SqliteType.Integer);
                var pMl    = cmd.Parameters.Add("$ml", SqliteType.Integer);
                var pBd    = cmd.Parameters.Add("$bd", SqliteType.Integer);
                var pLd    = cmd.Parameters.Add("$ld", SqliteType.Integer);
                var pStat  = cmd.Parameters.Add("$status", SqliteType.Text);
                var pFs    = cmd.Parameters.Add("$fs", SqliteType.Text);
                var pCargo = cmd.Parameters.Add("$cargo", SqliteType.Integer);
                var pCap   = cmd.Parameters.Add("$cap", SqliteType.Text);
                var pRaw   = cmd.Parameters.Add("$raw", SqliteType.Text);
                var pCal   = cmd.Parameters.Add("$cal", SqliteType.Text);

                foreach (var c in cells)
                {
                    pRun.Value   = runId;
                    pCell.Value  = (object?)c.Cell ?? DBNull.Value;
                    pRow.Value   = c.Row;
                    pBay.Value   = c.Bay;
                    pLev.Value   = c.Level;
                    pPb.Value    = c.ParamBay;
                    pPl.Value    = c.ParamLev;
                    // 캡처 자체가 실패해 위치값이 없으면 측정/편차는 NULL(엑셀의 '-' 대응).
                    pMb.Value    = c.HasPos ? (object)c.MeasBay : DBNull.Value;
                    pMl.Value    = c.HasPos ? (object)c.MeasLev : DBNull.Value;
                    pBd.Value    = c.HasPos ? (object)c.BayDiff : DBNull.Value;
                    pLd.Value    = c.HasPos ? (object)c.LevDiff : DBNull.Value;
                    pStat.Value  = (object?)c.Status ?? DBNull.Value;
                    pFs.Value    = (object?)c.FailStep ?? DBNull.Value;
                    pCargo.Value = c.Cargo ? 1 : 0;
                    pCap.Value   = Iso(c.CapturedAt);
                    pRaw.Value   = (object?)c.RawPath ?? DBNull.Value;
                    pCal.Value   = (object?)c.CalPath ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }

            tx.Commit();
            return runId;
        }

        private static object Iso(DateTime? dt)
            => (dt.HasValue && dt.Value != default) ? dt.Value.ToString("yyyy-MM-dd HH:mm:ss") : (object)DBNull.Value;
    }
}
