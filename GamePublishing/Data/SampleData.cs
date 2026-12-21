using GamePublishing.Models;
using GamePublishing.Models.Contracts;
using GamePublishing.Services;

namespace GamePublishing.Data;

/// <summary>
/// Bộ dữ liệu mẫu: 3 studio, 4 game, 6 người chơi, 5 máy chủ, 11 nhân vật, 9 giao dịch.
/// Máy chủ, nhân vật, giao dịch được tạo qua chính các phương thức nghiệp vụ.
/// </summary>
public static class SampleData
{
    public static Publisher CreatePublisher()
    {
        Transaction.SyncCounter(0);
        var p = new Publisher("Công ty Phát hành Game G1");

        var st1 = new Studio("ST01", "Thiên Long Studio", "Trung Quốc", "Lý Minh Hào", "hao.ly@thienlong.example", "0281234501");
        var st2 = new Studio("ST02", "Hanbit Games", "Hàn Quốc", "Kim Ji Ho", "jiho.kim@hanbit.example", "0281234502");
        var st3 = new Studio("ST03", "Sao Việt Interactive", "Việt Nam", "Trần Quốc Bảo", "bao.tq@saoviet.example", "0901234503");
        p.Studios.Add(st1);
        p.Studios.Add(st2);
        p.Studios.Add(st3);

        var g1 = new Game("G001", "Kiếm Vũ Giang Hồ", Genre.RolePlaying, 16, st1,
            new RevenueShareContract("HD-001", new DateTime(2024, 1, 10), 30));
        g1.Publish("GP-0101/QĐ-BTTTT", new DateTime(2024, 3, 15));
        g1.AddRevenue(2_400_000_000m);

        var g2 = new Game("G002", "Đại Chiến Tam Quốc", Genre.Strategy, 12, st2,
            new FixedFeeContract("HD-002", new DateTime(2024, 7, 1), 500_000_000m));
        g2.Publish("GP-0245/QĐ-BTTTT", new DateTime(2024, 9, 1));
        g2.AddRevenue(1_500_000_000m);

        var g3 = new Game("G003", "Biệt Đội Thép", Genre.Shooter, 18, st1,
            new MinimumGuaranteeContract("HD-003", new DateTime(2025, 3, 1), 35, 400_000_000m));
        g3.Publish("GP-0312/QĐ-BTTTT", new DateTime(2025, 5, 20));
        g3.AddRevenue(800_000_000m);

        var g4 = new Game("G004", "Vương Quốc Thẻ Bài", Genre.Card, 12, st3,
            new RevenueShareContract("HD-004", new DateTime(2025, 11, 1), 50));

        foreach (Game game in new[] { g1, g2, g3, g4 }) p.Games.Add(game);

        var p1 = new Player("P001", "Nguyễn Minh Quân", new DateTime(1998, 5, 12), "0912345001");
        var p2 = new Player("P002", "Trần Thu Hà", new DateTime(2001, 9, 3), "0912345002");
        var p3 = new Player("P003", "Lê Gia Huy", new DateTime(2010, 2, 20), "0912345003");
        var p4 = new Player("P004", "Phạm Đức Anh", new DateTime(1995, 7, 15), "0912345004");
        var p5 = new Player("P005", "Võ Ngọc Mai", new DateTime(2013, 11, 8), "0912345005");
        var p6 = new Player("P006", "Đỗ Hoàng Long", new DateTime(1990, 4, 25), "0912345006");
        foreach (Player player in new[] { p1, p2, p3, p4, p5, p6 }) p.Players.Add(player);

        Server s1 = p.OpenServer("G001-S01", "Thanh Long", g1, new DateTime(2024, 3, 15), 5000);
        Server s2 = p.OpenServer("G001-S02", "Bạch Hổ", g1, new DateTime(2024, 6, 1), 5000);
        Server s3 = p.OpenServer("G001-S03", "Chu Tước", g1, new DateTime(2024, 10, 1), 5000);
        Server s4 = p.OpenServer("G002-S01", "Xích Bích", g2, new DateTime(2024, 9, 1), 3000);
        Server s5 = p.OpenServer("G003-S01", "Alpha", g3, new DateTime(2025, 5, 20), 2000);

        Character quanKiem = p.CreateCharacter(p1, s1, "QuanKiem");
        Character quanTuong = p.CreateCharacter(p1, s4, "QuanTuong");
        Character quanSniper = p.CreateCharacter(p1, s5, "QuanSniper");
        Character haNguyet = p.CreateCharacter(p2, s1, "HaNguyet");
        Character haTuyet = p.CreateCharacter(p2, s2, "HaTuyet");
        Character huyLong = p.CreateCharacter(p3, s2, "HuyLong");
        Character huyTuong = p.CreateCharacter(p3, s4, "HuyTuong");
        Character ducAnhPro = p.CreateCharacter(p4, s5, "DucAnhPro");
        p.CreateCharacter(p4, s3, "AnhDao");
        Character maiMai = p.CreateCharacter(p5, s4, "MaiMai");
        p.CreateCharacter(p6, s3, "LongDe");
        p6.Lock();

        p.GetChannel("BANK").Process(quanKiem, 20_000_000m);
        p.GetChannel("WALLET").Process(quanTuong, 5_000_000m);
        p.GetChannel("STORE").Process(quanSniper, 2_000_000m);
        p.GetChannel("WALLET").Process(haNguyet, 3_000_000m);
        p.GetChannel("CARD").Process(haTuyet, 500_000m);
        p.GetChannel("CARD").Process(huyLong, 500_000m);
        p.GetChannel("CARD").Process(huyTuong, 200_000m);
        p.GetChannel("BANK").Process(ducAnhPro, 60_000_000m);
        p.GetChannel("WALLET").Process(maiMai, 100_000m);

        return p;
    }
}
