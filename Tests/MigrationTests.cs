using System;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Data.Entity.Migrations.Infrastructure;
using System.Data.Entity.Infrastructure;
using System.Linq;
using MiniStock.Data;
class MigrationTests {
    static int Main() {
        Database.SetInitializer<StockDbContext>(null);
        using (var db = new StockDbContext()) {
            var cs = new System.Data.SqlClient.SqlConnectionStringBuilder(db.Database.Connection.ConnectionString);
            if (!cs.DataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase) || !cs.InitialCatalog.StartsWith("MiniStockAcceptance_")) {
                Console.WriteLine("Refusing migration test outside dedicated LocalDB test database."); return 1;
            }
            try {
                var config = (DbMigrationsConfiguration)Activator.CreateInstance(typeof(StockDbContext).Assembly.GetType("MiniStock.Migrations.Configuration"), true);
                config.TargetDatabase = new DbConnectionInfo(cs.ConnectionString, "System.Data.SqlClient");
                var migrator = new DbMigrator(config);
                migrator.Update();
                using (var check = new StockDbContext()) {
                    if (check.Products.Count() != 5 || check.Products.Single(p=>p.Sku=="KLM-001").Stock != 100) throw new Exception("seed");
                    check.Database.ExecuteSqlCommand("UPDATE dbo.Products SET Stock=98 WHERE Sku='KLM-001'");
                }
                migrator.Update();
                using (var check = new StockDbContext()) if(check.Products.Single(p=>p.Sku=="KLM-001").Stock != 98) throw new Exception("seed reset");
                Console.WriteLine("PASS migration Up and idempotent seed");
                migrator.Update("0");
                using (var check = new StockDbContext()) if (check.Database.SqlQuery<int>("SELECT COUNT(*) FROM sys.tables WHERE name IN ('Products','Orders','OrderLines','StockMovements')").Single() != 0) throw new Exception("Down");
                Console.WriteLine("PASS migration Down");
                migrator.Update();
                Console.WriteLine("PASS reapply Up");
                return 0;
            } catch(Exception ex) { Console.WriteLine("FAIL migrations " + ex.GetType().Name); return 1; }
        }
    }
}
