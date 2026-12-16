using Microsoft.EntityFrameworkCore;

namespace Maintenance.Api;

public static class DemoData
{
    public static async Task InitializeAsync(MaintenanceDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Assets.AnyAsync()) return;

        var now = DateTimeOffset.UtcNow;
        var assets = new[]
        {
            new Asset { Code = "MTR-001", Name = "Motor principal", Location = "Linha 1", Criticality = "High" },
            new Asset { Code = "PMP-002", Name = "Bomba hidráulica", Location = "Utilidades", Criticality = "Medium" },
            new Asset { Code = "CMP-003", Name = "Compressor de ar", Location = "Casa de máquinas", Criticality = "High" }
        };
        db.Assets.AddRange(assets);
        await db.SaveChangesAsync();
        db.WorkOrders.AddRange(
            new WorkOrder { AssetId = assets[0].Id, Title = "Ruído no mancal", Description = "Ruído acima do padrão observado durante a ronda.", Priority = "High", Status = WorkOrderStates.Completed, AssignedTo = "Equipe A", FailureCause = "Desgaste do rolamento", ActionTaken = "Rolamento substituído e alinhamento verificado", CreatedAt = now.AddDays(-4), StartedAt = now.AddDays(-4).AddHours(1), CompletedAt = now.AddDays(-4).AddHours(3) },
            new WorkOrder { AssetId = assets[1].Id, Title = "Inspeção de vazamento", Description = "Verificar vazamento na conexão de descarga.", Priority = "Medium", Status = WorkOrderStates.InProgress, AssignedTo = "Equipe B", CreatedAt = now.AddHours(-5), StartedAt = now.AddHours(-4) },
            new WorkOrder { AssetId = assets[2].Id, Title = "Revisão de filtro", Description = "Troca programada de filtro para demonstração.", Priority = "Low", Status = WorkOrderStates.Open, AssignedTo = "Equipe A", CreatedAt = now.AddHours(-2) }
        );
        await db.SaveChangesAsync();
    }
}
