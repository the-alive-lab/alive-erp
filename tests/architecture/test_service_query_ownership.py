import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from check_service_query_ownership import inspect


class ServiceQueryOwnershipTests(unittest.TestCase):
    def test_owner_persistence_and_internal_reads_are_not_prohibited(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "src").mkdir()
            (root / "src" / "Persistence.cs").write_text(
                'migration.Sql("CREATE TABLE [Service].[Facts] (Id int)");\n'
                'var sql = "SELECT * FROM [Service].[Facts]";\n', encoding="utf-8"
            )
            self.assertEqual([], inspect(root))

    def test_view_ddl_detected_in_raw_dynamic_and_split_literals(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "src").mkdir()
            (root / "tools").mkdir()
            for name, source in {
                "src/a.cs": "EXEC(N'CREATE VIEW [Consumer].[ReadV1] AS SELECT 1');",
                "src/b.sql": "CREATE OR ALTER VIEW [Consumer].[ReadV2] AS SELECT 1;",
                "src/c.cs": 'migration.Sql("CREATE " + "VIEW [Consumer].[ReadV3]");',
                "tools/d.sql": "DROP MATERIALIZED VIEW consumer.read;",
                "src/e.cs": "migration.CreateView(name);",
            }.items():
                (root / name).write_text(source, encoding="utf-8")
            self.assertEqual(5, len(inspect(root)))

    def test_reviewed_debt_cannot_expand_or_disappear_without_review(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "src").mkdir()
            file = root / "src" / "legacy.sql"
            file.write_text("CREATE VIEW legacy AS SELECT 1;", encoding="utf-8")
            ledger = root / "ledger.json"
            ledger.write_text(json.dumps({
                "src/legacy.sql": {
                    "sha256": hashlib.sha256(file.read_bytes()).hexdigest(),
                    "kind": "legacy-debt",
                    "reason": "Historical migration; transfer tracked separately.",
                },
            }), encoding="utf-8")
            self.assertEqual([], inspect(root, ledger))
            (root / "src" / "new.sql").write_text("CREATE VIEW new AS SELECT 2;", encoding="utf-8")
            self.assertEqual(1, len(inspect(root, ledger)))
            file.write_text("ALTER VIEW legacy AS SELECT 3;", encoding="utf-8")
            self.assertEqual(2, len(inspect(root, ledger)))
            file.unlink()
            self.assertIn("stale ownership ledger entry", "\n".join(inspect(root, ledger)))


if __name__ == "__main__":
    unittest.main()
