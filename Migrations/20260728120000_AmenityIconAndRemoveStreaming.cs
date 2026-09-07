using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{

public partial class AmenityIconAndRemoveStreaming : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'wifi' WHERE Id = 1");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'fridge' WHERE Id = 4");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'iron' WHERE Id = 6");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'hairdryer' WHERE Id = 10");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'towel' WHERE Id = 11");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'fireplace' WHERE Id = 20");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'dishwasher' WHERE Id = 29");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'kettle' WHERE Id = 30");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'stove' WHERE Id = 31");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = 'oven' WHERE Id = 32");
        migrationBuilder.Sql("DELETE FROM Amenities WHERE Id IN (33, 34)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("INSERT INTO Amenities (Id, Name, Icon, Category, SortOrder, Scope) VALUES (33, 'Netflix', '🎬', 'Szórakozás', 33, 1)");
        migrationBuilder.Sql("INSERT INTO Amenities (Id, Name, Icon, Category, SortOrder, Scope) VALUES (34, 'Streaming szolgáltatások', '📡', 'Szórakozás', 34, 1)");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '📶' WHERE Id = 1");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🧊' WHERE Id = 4");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '👕' WHERE Id = 6");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '💨' WHERE Id = 10");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🛁' WHERE Id = 11");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🔥' WHERE Id = 20");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🍽️' WHERE Id = 29");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🫖' WHERE Id = 30");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🔥' WHERE Id = 31");
        migrationBuilder.Sql("UPDATE Amenities SET Icon = '🥧' WHERE Id = 32");
    }
}
}
