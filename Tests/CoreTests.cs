using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using VanDao.Core;

/// <summary>Logic tests for the engine-independent core. Exit code 0 only when every test passes.</summary>
static partial class CoreTests
{
    static string dataDir;
    static string combatJson, abilityJson, cosmeticJson;
    static CombatTuning tuning;
    static Dictionary<string, AbilityDef> abilities;
    static AbilityDef wind;

    sealed class CheckFailed : Exception { public CheckFailed(string m) : base(m) { } }
    static void Check(bool ok, string what) { if (!ok) throw new CheckFailed(what); }
    static void Equal<T>(T expected, T actual, string what) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new CheckFailed(what + ": expected " + expected + ", got " + actual); }
    static T Throws<T>(Action a, string what) where T : Exception
    {
        try { a(); } catch (T e) { return e; }
        throw new CheckFailed(what + ": expected " + typeof(T).Name);
    }

    /// <summary>One line for every land of 60 worlds. The lines must be the same on .NET and on Unity's Mono, or a save would open on another map.</summary>
    static void MapSample()
    {
        var lines = new string[60];
        Started("no-such-folder/slot.json", "map0"); // once alone: Unity's Mono falls over when several threads read their first enum at the same moment
        System.Threading.Tasks.Parallel.For(0, lines.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
        {
            World w = Started("no-such-folder/slot.json", "map" + i).World;
            var all = new StringBuilder();
            foreach (Place p in new[] { Place.Forest, Place.Slope, Place.Cave, Place.Rift, Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether })
            {
                WildMap m = w.Map(p);
                var said = new StringBuilder();
                void Add(Vec2 v) => said.Append(Math.Round(v.X, 3).ToString("F3", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(Math.Round(v.Y, 3).ToString("F3", System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
                foreach (Column c in m.Solid) Add(c.Position);
                foreach (Vec2 v in m.Gates.Values) Add(v);
                foreach (Vec2 v in m.Points.Values) Add(v);
                foreach (Vec2 v in m.Nooks) Add(v);
                if (p >= Place.Plain && p < Place.Sky) { foreach (Vec2 v in w.VeinOf(p).Eyes) Add(v); foreach (InsightPlace at in w.Insight.Places) if (at.Land == p) Add(w.SpotOf(at)); foreach (string at in p == Place.Plain ? new[] { "hut", "weasel", "bowl" } : p == Place.Coast ? new[] { "otter", "leash" } : new[] { "lampcat" }) Add(w.BeastSpot(p, at)); }
                if (p == Place.Nether) { Add(w.FordAt); foreach (Vec2 v in w.PostAt) Add(v); }
                foreach (var y in Later) if (y.land == p) Add(w.BeastSpot(p, y.id));
                if (p == Place.Mount) { Add(w.StairAt); foreach (Vec2 v in w.StoneAt) Add(v); }
                if (p == Place.Sky) { Add(w.UpdraftAt); foreach (Isle isle in w.MapOf(w.StateOf(p)).Sky.Isles) Add(isle.At + new Vec2(isle.Radius, isle.Reach(new Vec2(1, 2)))); }
                uint hash = 2166136261;
                foreach (char c in said.ToString()) hash = (hash ^ c) * 16777619;
                all.Append(i + " " + p + " " + m.Attempts + " " + m.Solid.Count + " " + hash.ToString("x8") + "\n");
            }
            lines[i] = all.ToString();
        });
        Console.Write(string.Concat(lines));
    }

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        dataDir = args[0];
        combatJson = File.ReadAllText(Path.Combine(dataDir, "combat.p0.json"));
        abilityJson = File.ReadAllText(Path.Combine(dataDir, "abilities.p0.json"));
        cosmeticJson = File.ReadAllText(Path.Combine(dataDir, "cosmetics.p0.json"));
        tuning = CombatTuning.Parse(combatJson);
        abilities = AbilityDef.ParseAll(abilityJson);
        wind = abilities["sword.returning_wind"];

        if (args.Length > 1 && args[1] == "names") { NameSample(args.Length > 2 ? args[2] : "ben-tro"); return 0; }

        if (args.Length > 1 && args[1] == "maps") { MapSample(); return 0; }
        if (args.Length > 1 && args[1] == "dreams") { DreamSample(); return 0; }
        if (args.Length > 1 && args[1] == "pace") { PaceSample(); return 0; }

        var tests = new (string, Action)[]
        {
            ("Sổ tay: đường từ mọi nơi tới mọi nơi, đi theo mũi tên", BookWays),
            ("Sổ tay: đi theo một việc, lưu, xong thì tự gạch", BookFollows),
            ("Sổ tay: gạch dòng thì báo, người dời chỗ thì chỉ theo", BookKeepsUp),
            ("Người và đài tới sau không đứng trong hang thú", LateOnesKeepAway),
            ("Sổ tay: hỏi thăm, mỗi người mỗi ngày một chuyện", BookNews),
            ("Sổ tay: trang điều đã hiểu, phím và thẻ", BookLessons),
            ("Sổ tay: mọi dòng ở mọi vùng, mọi bản lưu cũ đều đủ chữ", BookEverywhere),
            ("Chợ Quỷ: xuống hầm, đeo mặt nạ, đi khắp chợ, lên lại", MarketWay),
            ("Chợ Quỷ: ba tiếng gọi, trả vọt, trả muộn, nét mặt khách", MarketSale),
            ("Chợ Quỷ: giá qua bốn mươi phiên", MarketFair),
            ("Chợ Quỷ: món quay lại, bán không hỏi, gửi đấu", MarketThings),
            ("Chợ Quỷ: xẻ đá", MarketStones),
            ("Chợ Quỷ: chuyện còn lại trên đường", MarketRoad),
            ("Chợ Quỷ: chiếc hòm", MarketBox),
            ("Chợ Quỷ: lưu, nạp, mở bản lưu cũ", MarketSaved),
            ("Chợ Quỷ: đủ chữ, dữ liệu sai bị từ chối", MarketData),
            ("Đài đấu: lối lên, ngày mở, ngày đóng, ra về", ArenaWay),
            ("Đài đấu: tám người, ba vòng, trận của người khác", ArenaBouts),
            ("Đài đấu: tay khá, tay chậm, đứng yên", ArenaHands),
            ("Đài đấu: năm lệ, ra khỏi vòng, đếm đòn, gió", ArenaRules),
            ("Đài đấu: tiền cược không đẻ ra tiền", ArenaBets),
            ("Đài đấu: thưởng, bảng tên", ArenaPrizes),
            ("Đài đấu: chuyện thằng bé", ArenaBoy),
            ("Đài đấu: chuyện cái trống", ArenaDrum),
            ("Đài đấu: lưu, nạp, mở bản lưu cũ", ArenaSaved),
            ("Đài đấu: đủ chữ, đủ hình, dữ liệu sai bị từ chối", ArenaData),
            ("Động phủ: xin đồ, trả tiền, mỗi người một thứ", HomeAsked),
            ("Động phủ: bày đồ không bít lối, tám động khác nhau", HomePlaced),
            ("Động phủ: ngũ hành nuôi và khắc, hơi nhà ba ngày", HomeBreathes),
            ("Động phủ: vườn thuốc, bếp, đèn, sách, giá kiếm", HomeGrows),
            ("Động phủ: khách tới uống trà", HomeVisited),
            ("Động phủ: ai dời đồ, nấp mà xem", HomeKept),
            ("Động phủ: người giữ nhà", HomePuppetLives),
            ("Động phủ: bấm phím bừa", HomeKeys),
            ("Động phủ: lưu, nạp, mở bản lưu cũ", HomeSaved),
            ("Động phủ: đủ chữ, đủ hình, dữ liệu sai bị từ chối", HomeData),
            ("Nghề câu: chỗ nước ở sáu vùng, không vướng gì, không ai lội qua", PoolsFit),
            ("Nghề câu: quăng, giật, giằng với nhiều kiểu tay", PoolsFished),
            ("Nghề câu: con già chỉ tới với người quen nước", OldOnesCome),
            ("Nghề câu: giữ, thả, giới hạn ngày, sổ câu", CatchKept),
            ("Nghề câu: ông lão, quà, ba kết cục", AnglerTalks),
            ("Nghề câu: bấm phím bừa", AnglingKeys),
            ("Nghề câu: lưu, nạp, mở bản lưu cũ", AnglingSaved),
            ("Nghề câu: đủ chữ, đủ hình, dữ liệu sai bị từ chối", AnglingData),
            ("Nhập Mộng: tìm sạp gối, nằm xuống, một gian, một mảnh, tỉnh dậy", DreamWay),
            ("Nhập Mộng: gian vây, giữ đèn, nhặt mảnh, sao rơi, gian lặng", DreamRooms),
            ("Nhập Mộng: phòng nào cũng đi được, đêm nào cũng khác", DreamFloors),
            ("Nhập Mộng: năm loại bóng báo đòn, trúng, né và vỡ", DreamShapes),
            ("Nhập Mộng: sáu luật mộng", DreamLaws),
            ("Nhập Mộng: từng mảnh mộng làm đúng việc của nó", DreamBoonsWork),
            ("Nhập Mộng: ba kiểu nút", DreamKnots),
            ("Nhập Mộng: ngã thì tỉnh, đổi cát", DreamFalling),
            ("Nhập Mộng: gỡ hoặc lấy, rồi tới cái gối cuối", DreamersEnd),
            ("Nhập Mộng: tay chơi chậm một phần ba giây vẫn xong tầng đầu", DreamHands),
            ("Nhập Mộng: lưu, nạp, mở bản lưu cũ", DreamSaved),
            ("Dọc đường: người tới lúc nào, ở đâu", RoadMeets),
            ("Dọc đường: mọi chuyện đều có đầu đuôi và lời", RoadStories),
            ("Dọc đường: so kiếm", RoadDuel),
            ("Dọc đường: đuổi bắt", RoadChase),
            ("Dọc đường: hộ pháp", RoadGuard),
            ("Dọc đường: dắt đi", RoadEscort),
            ("Dọc đường: ba cái bát", RoadCups),
            ("Dọc đường: sợi buộc chín, để lâu, và sét", RoadTies),
            ("Dọc đường: người mang ơn đỡ một tia sét", RoadStorm),
            ("Dọc đường: lưu, nạp, mở bản lưu cũ", RoadSaved),
            ("Dọc đường: dữ liệu sai bị từ chối", RoadData),
            ("Mượn thế: chỗ đất nghe trong sáu vùng", LandSpots),
            ("Mượn thế: đạp bộ bằng tay chậm", LandHands),
            ("Mượn thế: mượn, thả, nợ, trả, tin", LandDebts),
            ("Mượn thế: sáu thế làm sáu việc", LandForces),
            ("Mượn thế: kẻ đòi nợ", LandCreditors),
            ("Hóa Thần: bốn vùng tin, hết nợ, đất thở", LandGate),
            ("Hóa Thần: lôi kiếp có đạo lớn và đạo cuối", LandStorm),
            ("Hóa Thần: đất trả lời ở mọi nơi, thả cùng lúc", LandSpirit),
            ("Bà gánh đất: chuyện quả đồi, ba lối", LandTale),
            ("Mượn thế: lưu, nạp, mở bản lưu cũ", LandSaved),
            ("Mượn thế: đủ chữ, đủ hình, dữ liệu sai bị từ chối", LandData),
            ("Tiếng đồn: chỗ đứng của bảng gỗ", FameSpots),
            ("Tiếng đồn: lan ra, đổi giá, phai đi", FameSpreads),
            ("Tiếng đồn: giấy truy nã và thay đồ", FameWanted),
            ("Tiếng đồn: người gặp dọc đường", FameRoad),
            ("Tiếng đồn: người cùng tên", FameTwin),
            ("Tiếng đồn: bấm phím bừa, lưu nạp giữa chừng", FameKeys),
            ("Tiếng đồn: lưu, nạp, mở bản lưu cũ", FameSaved),
            ("Tiếng đồn: đủ chữ, đủ hình, dữ liệu sai bị từ chối", FameData),
            ("Vết thương: lều thuốc đứng gần đường, không đè lên ai", HurtSpots),
            ("Vết thương: đòn nào để lại vết gì, và khi nào thì không", HurtBlows),
            ("Vết thương: băng bó, lành, sẹo, và chỗ có người chữa", HurtDressing),
            ("Vết thương: né sát rồi chém trúng chân hay tay", HurtSoft),
            ("Vết thương: người nằm trên chiếu và người từng thua", HurtTent),
            ("Vết thương: người băng vết thương, mọi ngả", HurtEnds),
            ("Vết thương: lưu, nạp, bản lưu cũ vẫn mở", HurtSaved),
            ("Vết thương: bấm bừa quanh lều không lộ chữ hỏng", HurtKeys),
            ("Vết thương: đủ chữ, đủ hình, dữ liệu sai bị từ chối", HurtData),
            ("Người khắc bia: chỗ đứng trong năm vùng", SteleSpotsStand),
            ("Người khắc bia: ba lần gặp, các câu trả lời", SteleWay),
            ("Người khắc bia: tên khác một dấu", SteleNames),
            ("Người khắc bia: đọc tên bằng tay chậm", SteleHands),
            ("Người khắc bia: đục, thưa, bỏ đi, thua", SteleRules),
            ("Người khắc bia: các lối kết và ngày trôi", SteleEnds),
            ("Người khắc bia: lưu, nạp, mở bản lưu cũ", SteleSaved),
            ("Người khắc bia: đủ chữ, đủ hình, dữ liệu sai bị từ chối", SteleData),
            ("Nhập Mộng: đủ chữ, dữ liệu sai bị từ chối", DreamData),
            ("Màn hình đầu: chơi tiếp bản mới nhất, chơi mới không đè bản cũ", MenuTitle),
            ("Bản lưu cũ vẫn mở được từ màn hình đầu", MenuOldSave),
            ("Nhiều ô lưu: ghi, hỏi trước khi đè, xóa", MenuSlots),
            ("Tự lưu không đụng ô của người chơi", MenuAutoSave),
            ("Gục rồi có đường quay lại", MenuFallen),
            ("Mỗi phím một việc, chữ trong game gọi đúng phím", KeysMean),
            ("Đổi phím, trùng phím, bỏ trống, nhớ qua lần mở sau", KeysChange),
            ("Mọi mục cài đặt đều chỉnh được và được nhớ", SettingsTurn),
            ("Lời thoại chia trang vừa mắt, không mất chữ", TalkPagesFit),
            ("Nói chuyện theo trang, tên hiện sau khi biết", TalkByPages),
            ("Mua, bán, mua lại", TradeBothWays),
            ("Vứt đồ, nhặt lại, lưu và nạp", DropAndPickUp),
            ("Lắp, đổi chỗ, bỏ chiêu trong ô", SkillsArranged),
            ("Tay chân, tóc, áo liền một mạch ở mọi thế", LimbsStayWhole),
            ("Tóc bay về sau khi chạy", ClothFollowsTheRun),
            ("Đòn vung từ trên xuống ở cả hai phía", SwingComesFromAbove),
            ("Đứng yên: bốn lần trúng hạ người chơi", StandStill),
            ("Bốn nhát hợp lệ hạ địch", FourSlashes),
            ("Một nhát chỉ trúng một lần", OneHitPerSlash),
            ("Chém ngoài cung và ngoài tầm không trúng", SlashMisses),
            ("Báo đòn 650 ms, khóa hướng 250 ms cuối, hồi 900 ms", TelegraphTiming),
            ("Lướt đúng nhịp né được đòn", DashOnTime),
            ("Lướt sai nhịp vẫn trúng đòn", DashWrongTime),
            ("Biên khung né đúng 30 và 130 ms", DashWindowEdges),
            ("Lướt đi 2,2 đơn vị, hồi 1,2 giây", DashDistanceAndCooldown),
            ("Lướt không xuyên cột", DashDoesNotCrossColumn),
            ("Đứng sau cột chặn đòn và tầm nhìn", BehindColumn),
            ("Đi chéo không nhanh hơn, không ra khỏi sân", DiagonalAndBounds),
            ("Chơi lại ba lần cho cùng nhật ký", RestartThreeTimes),
            ("Bộ đệm phím nối nhát thứ hai và tự hết hạn", InputBuffer),
            ("Kiếm Hồi Phong: 12 mỗi lượt, tốn 12 linh lực, hồi chiêu", ReturningWindBasics),
            ("Kiếm quay về theo vị trí mới của người chơi", SwordReturnsToMovedPlayer),
            ("Kiếm rời tay thì không chém được", NoSlashWhileSwordAway),
            ("Kiếm bay ra bị cột chặn", SwordStopsAtColumn),
            ("Trúng đòn làm đứt vận chiêu, không mất linh lực", CastInterrupted),
            ("Linh lực hồi 4 mỗi giây sau 1 giây", QiRegen),
            ("Đổi skin và áo giữ nguyên nhật ký chiến đấu", CosmeticsDoNotChangeCombat),
            ("Skin khai báo sát thương bị từ chối", SkinWithDamageRejected),
            ("Dữ liệu hỏng báo đúng chỗ lỗi", BadDataReported),
            ("Lục Nghi thấy tận mắt", FerrymanSaw),
            ("Lục Nghi chỉ nghe tiếng, không biết ai làm", FerrymanHeard),
            ("Đèn tắt: gã bỏ đánh đi thắp, xong thì quay lại đánh", LampDistracts),
            ("Thắp lại đèn trước mặt gã thì hòa", LampPeace),
            ("Chém khi gã quay lưng: mất cơ hội hòa, không lặp lại được", LampBetrayal),
            ("Bỏ qua ngọn đèn không đổi trận đánh", LampIgnored),
            ("Đường kiếm làm tắt đèn không tính là đánh lén", LampSameThrow),
            ("Hai người cùng thắp: đèn không tắt lại, ai xong trước thì tính người đó", LampTogether),
            ("Hòa rồi lỡ tay chém: gã đỡ một lần, lần sau mới là phản", LampGuarded),
            ("Hòa rồi dập đèn: hết hòa, thắp lại thì hòa tiếp", LampOutAfterPeace),
            ("Lưu và nạp giữ hòa ước, đèn và mối thù", LampSaved),
            ("Lưu rồi nạp giữ người, đồ, ký ức, vết thương, kết quả", SaveRoundTrip),
            ("Lưu được ở mọi hướng nhìn", SaveAnyFacing),
            ("Không lưu giữa giao tranh", NoSaveInCombat),
            ("Save hỏng thì lấy bản dự phòng và không ghi đè bản tốt", CorruptSaveUsesBackup),
            ("Save mới hơn không bị nạp hay ghi đè", NewerSaveProtected),
            ("Bản lưu cũ từ trước khi gã biết đỡ đòn vẫn nạp được", OldSaveStillLoads),
            ("Ghi lỗi giữ nguyên bản cũ", FailedWriteKeepsOld),
            ("Mã trang phục lạ được giữ và vẽ bằng hình dự phòng", UnknownPartKept),
            ("Màn hình chặn lệnh chiến đấu khi UI đang mở", FlowGatesInput),
            ("Thua ba lần, chơi lại không nhân đôi gì", FlowRetry),
            ("F5 giữa trận chờ rồi tự lưu, mở lại game nạp đúng", FlowDeferredSave),
            ("Biển kết thúc tắt khi trận đánh tiếp, hiện lại khi thắng", FlowBannerFollowsFight),
            ("Khung hình nhanh hay chậm cho cùng trận đấu", FlowFrameRate),
            ("Mọi chữ game dùng đều có bản tiếng Việt", TextComplete),
            ("Dân bến không làm trận đánh khác đi một tick", FolkDoNotTouchTheFight),
            ("Dân bến tránh khi đánh nhau rồi quay lại chỗ làm", FolkStepAside),
            ("Mỗi người chỉ nhớ điều mình thấy hoặc nghe từ chỗ mình đứng", FolkWitness),
            ("Nói chuyện mới biết tên, chém sau lưng thì không ai cho tên", FolkNames),
            ("Lưu và nạp giữ nguyên người, tên, điều đã biết; bản lưu cũ vẫn mở", FolkSaved),
            ("Bãi Lau: giơ đèn thì cô em ra, đi sát thì chạy, hết chỗ chạy mới đứng lại", ReedsSearch),
            ("Tìm em: hỏi dân, chở đi, đưa về, gã thôi chờ", SearchBringsHerHome),
            ("Tìm em: đuổi thì cô không theo về, hứa im lặng rồi vẫn nói thật được", SearchChased),
            ("Tìm em: giết anh rồi nói dối, có nhân chứng thì lộ, không ai thấy thì thôi", SearchLieFound),
            ("Tìm em: không có đường nào bị kẹt, dân thấy chém lén vẫn chỉ chỗ", SearchNeverStuck),
            ("Tìm em: lưu và nạp ở mọi bước, bản lưu cũ vẫn mở", SearchSaved),
            ("Ba con đường: đọc môn quy, thử việc, vào, rời, vào lại", PathsJoinAndLeave),
            ("Ba con đường: đêm canh đèn, đứng yên thì trượt, chạy đều thì giữ được", PathsWatch),
            ("Ba con đường: tán tu có chỗ ngồi, có giá, không bị trừ ngầm", PathsAlone),
            ("Ba con đường: đặt tên, lập phái, sổ quỹ, giao chìa khóa, người bỏ đi", PathsFound),
            ("Ba con đường: chuyện nghe ở người này mở câu hỏi cho người khác", PathsThreads),
            ("Ba con đường: lưu và nạp ở mọi bước, bản lưu cũ vẫn mở", PathsSaved),
            ("Ba con đường: 200 thế giới, tán tu lâu hơn đệ tử nhưng không kẹt", PathsBalance),
            ("Mở đầu: trên đò đêm không rơi xuống nước, không lưu, nhìn được mọi thứ", OpeningBoat),
            ("Mở đầu: ba thân phận, hai cách trả lời, đi hết tới ngọn đèn", OpeningOrigins),
            ("Mở đầu: ba thân phận xuất phát ngang nhau, chỉ khác câu chuyện", OpeningGivesAndTakes),
            ("Mở đầu: sông đi theo việc người chơi làm, bị níu thuyền, không ai chìm", OpeningRiver),
            ("Mở đầu: vạch trên bến, nói qua vạch, ba cách bắt đầu trận", OpeningLine),
            ("Mở đầu: cú lao, cột chặn, gió tắt đèn cho ai cũng thấy", OpeningFight),
            ("Mở đầu: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", OpeningSaved),
            ("Mở đầu: đủ lời thoại", OpeningText),
            ("Quá khứ: ba thân phận, ba lúc của ngọn đèn, thứ tự nào cũng tới nơi", PastWay),
            ("Quá khứ: người quen đều có lời, và còn đường đi tiếp", PastPeople),
            ("Quá khứ: mọi chuyện khác ngã ngũ rồi thì vẫn tìm được", PastAnyWorld),
            ("Quá khứ: hệ quả còn lại sau mỗi lựa chọn", PastStays),
            ("Quá khứ: bảng tên", PastName),
            ("Quá khứ: lưu và nạp, bản lưu thật của phiên bản trước đi được tới cuối", PastSaved),
            ("Quá khứ: sau 100 năm bế quan vẫn đi được", PastYears),
            ("Quá khứ: đủ chữ, dữ liệu sai bị báo", PastWords),
            ("Tạo nhân vật: đặt tên, đổi dung mạo, xuống đò, tên chỉ người được nghe mới biết", MakerNewLife),
            ("Tạo nhân vật: gõ tên bằng bộ gõ tiếng Việt, Telex, VNI, dựng sẵn và tổ hợp", MakerTyping),
            ("Tạo nhân vật: lưu, nạp, bản lưu cũ giữ nguyên người và đặt tên sau được", MakerSaved),
            ("Tạo nhân vật: chọn gì cũng không đổi trận đánh, chọn gì cũng có hình", MakerOnlyLooks),
            ("Vẽ pixel: ai cũng vẽ được ở mọi hướng, mọi thế, không cụt hình", EverybodyIsPainted),
            ("Cảnh giới: nạp khí phải đứng yên, dòng khí cho nhiều hơn", RealmsBreath),
            ("Cảnh giới: vòng khí công ra kiếm khí, vòng khí thủ đỡ thay thân", RealmsCircuit),
            ("Cảnh giới: đan khí đầy theo nhịp đánh, che thân hoặc xả ra", RealmsCore),
            ("Cảnh giới: lôi kiếp né được, đứng yên thì gục mà không chết", RealmsStorm),
            ("Cảnh giới: đan dược, hộ pháp, vá đạo cơ", RealmsHelp),
            ("Cảnh giới: đạp kiếm qua sông, người bến nhìn thấy", RealmsFlight),
            ("Cảnh giới: đi hết hai lần đột phá, lưu và nạp", RealmsPlayed),
            ("Người tu hành: mỗi cảnh thêm một chiêu, khí hộ thân, hóa hai", AdeptKits),
            ("Nhịp tu luyện: một đường không đi hết, đóng cửa lâu cũng vậy", PaceOneWay),
            ("Nhịp tu luyện: đi đủ đường thì mỗi cảnh một nhiều việc hơn", PaceAllWays),
            ("Nhịp tu luyện: người cùng tu càng cao càng ít, năm nào cũng có người mới", PaceOthers),
            ("Đồng đạo: mở thêm vùng thì gặp thêm người, và người cao hơn", FellowsCome),
            ("Đồng đạo: tự đột phá, có người qua, có người gục, có người không về", FellowsTry),
            ("Đồng đạo: luận đạo, tỷ thí, trao thuốc, hỏi đường, đứng canh", FellowsTalk),
            ("Đồng đạo: lưu và mở lại, cả bản lưu cũ", FellowsSaved),
            ("Đồng đạo: đủ chữ, đủ hình, dữ liệu sai bị từ chối", FellowsData),
            ("Người tu hành: tay khá thắng được, tay chậm thì chưa chắc", AdeptHands),
            ("Người tu hành: thần thức, ai cũng tiến dần", AdeptSense),
            ("Người tu hành: thú thường ngại người cảnh cao", AdeptAwe),
            ("Cửa cảnh giới: mỗi cửa đòi gì, thiếu gì thì không qua", GateAsks),
            ("Cửa cảnh giới: hỏi đường người đi trước", GateLines),
            ("Cửa cảnh giới: tám đường tu vi, gốc nổi và gốc sâu", GateWays),
            ("Cửa cảnh giới: vấn tâm", GateHeart),
            ("Cửa cảnh giới: vật dẫn nào để lại dấu ấy", GateSeeds),
            ("Cửa cảnh giới: gục thì trả giá, và nhớ chỗ gục", GateFalls),
            ("Cửa cảnh giới: lưu, nạp, mở bản lưu cũ", GateSaved),
            ("Cửa cảnh giới: đủ chữ, dữ liệu sai bị từ chối", GateData),
            ("Thanh chiêu: chiêu mới học tự vào ô, bấm ô nào ra chiêu ô đó", BarLearnsAndFires),
            ("Thanh chiêu: xếp lại bằng phím và chuột, một chiêu không nằm hai ô", BarRearranged),
            ("Thanh chiêu: giữ phím nạp khí, phím còn giữ từ bảng khác thì không tính", BarHeldKey),
            ("Đồ đạc: dữ liệu đủ chữ, đủ hình, đủ chỗ nhặt, món nào cũng khác món khác", ItemsWhole),
            ("Đồ đạc: mặc vào cởi ra không cộng dồn, không đổi giữa trận, tay không bao giờ trống", ItemsWorn),
            ("Đồ đạc: từng hiệu ứng làm đúng điều nó nói", ItemsWork),
            ("Đồ đạc: rương, xác, mua, được cho", ItemsFound),
            ("Đồ đạc: trộm có người thấy, người chỉ thấy mất, trả và đền", ItemsStolen),
            ("Đồ đạc: có người nhận ra món thật, thời trang thì không ai nhận ra gì", ItemsRecognised),
            ("Đồ đạc: túi mở bằng I, thời trang ở trang bên cạnh", ItemsBoard),
            ("Đồ đạc: món nào mặc vào cũng hiện trên người, không món nào giống món nào", GearIsSeen),
            ("Đồ đạc: giấu áo và mũ đang mặc không đổi chỉ số", GearCovered),
            ("Đồ đạc: bản lưu thật của phiên bản trước mặc đúng đồ, nhớ thứ đã giấu", GearSaved),
            ("Đồ đạc: lưu và nạp không mất không nhân đôi, bản lưu cũ có đồ ban đầu", ItemsSaved),
            ("Chiêu mới: dữ liệu đủ chữ, đủ hình, chiêu nào cũng có chỗ học", ArtsWhole),
            ("Chiêu mới: chưa học thì không dùng được, không đổi trận đánh cũ", ArtsNeedLearning),
            ("Chiêu mới: kiếm giữ chỗ, thu rồi rút, đổi chỗ, khóa vòng", ArtsSword),
            ("Chiêu mới: phù bày đất, nước dẫn sét, băng vỡ về phía bên kia, đọc ngược", ArtsTalisman),
            ("Chiêu mới: thể tu đổi đòn lấy kình", ArtsBody),
            ("Chiêu mới: người đã hòa thì không bị phép dưới đất làm hại, trúng đòn thì đứt phép", ArtsAtPeace),
            ("Chiêu mới: giữa lôi kiếp và khi so kiếm", ArtsInTheStorm),
            ("Chiêu mới: học từ người, từ sách, hết ô thì chờ ở bảng", ArtsLearned),
            ("Chiêu mới: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", ArtsSaved),
            ("Chiêu mới: 240 trận bấm bừa mọi chiêu không vỡ quy tắc", ArtsAtRandom),
            ("Vùng hoang: 400 thế giới, chỗ nào cũng đi tới được, cùng seed cùng bản đồ", WildMaps),
            ("Vùng hoang: đồ nhặt chia theo seed, không món nào ở hai chỗ", WildFinds),
            ("Vùng hoang: đi bộ từ bến lên núi và về, bị đuổi thì chạy được", WildWalk),
            ("Vùng hoang: bốn kiểu địch đều thắng được, đứng yên thì gục mà không chết", WildFoes),
            ("Vùng hoang: chuyện giữa mùa đi hết mọi ngả", WildRoot),
            ("Vùng hoang: động phủ ba lối vào, việc làm được bên trong", WildCave),
            ("Vùng hoang: bí cảnh ba kiểu thử, một món mang ra", WildRift),
            ("Vùng hoang: cùng seed, chọn khác thì thế giới khác lâu dài", WildConsequence),
            ("Vùng hoang: mọi câu đều có chữ, không câu nào dở dang", WildWords),
            ("Vùng hoang: đời mới là thế giới mới, thử lại thì giữ thế giới cũ", WildNewLife),
            ("Vùng hoang: lưu và nạp ở mọi nơi, bản lưu thật của phiên bản trước vẫn mở", WildSaved),
            ("Bến cũ: mỗi đòn đều có cách tránh như lời nhắc", WardenMoves),
            ("Bến cũ: hắn học từ điều hắn thấy", WardenLearns),
            ("Bến cũ: ba lối đánh đều thắng được, bấm bừa không vỡ", WardenWon),
            ("Bến cũ: thua thì mất một đêm, bỏ đi được", WardenLost),
            ("Bến cũ: mọi kết cục và hậu quả", WardenEnds),
            ("Bến cũ: lối không cần đánh", WardenFreed),
            ("Bến cũ: mọi câu đều có chữ, dữ liệu sai bị báo", WardenWords),
            ("Bến cũ: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", WardenSaved),
            ("Bế quan: bảng chọn nói đủ điều kiện và cái giá", SeclusionOffered),
            ("Bế quan: 100 năm trên 12 thế giới, người chết không ở lại, không ai trùng, của cải không tự mất", SeclusionCentury),
            ("Bế quan: cùng thế giới khác quyết định thì để lại khác nhau", SeclusionBranches),
            ("Bế quan: có chuyện thì cửa mở đúng lúc, dặn đừng gõ thì không", SeclusionWoken),
            ("Bế quan: môn phái sống qua người lập, sổ khớp từng đồng", SeclusionSect),
            ("Bế quan: thanh đao cũ có chủ mới", SeclusionSabre),
            ("Bế quan: nói chuyện với mọi người sau 1, 10 và 100 năm, câu nào cũng đủ chữ", SeclusionTalk),
            ("Bế quan: mọi chuyện trong sổ có chữ, dữ liệu sai bị báo", SeclusionWords),
            ("Bế quan: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", SeclusionSaved),
            ("Đồng ngoài đê: 60 thế giới, mọi mốc, ổ và hốc đều đi tới được, đường không bị chắn", PlainMaps),
            ("Đồng ngoài đê: đi bộ qua cả chín mốc rồi ra sườn núi, bản đồ ghi đủ", PlainWalk),
            ("Đồng ngoài đê: thú canh ổ, đuổi xa thì về, thua thì tỉnh lại ở chợ", PlainLairs),
            ("Đồng ngoài đê: đồ giấu mỗi thế giới một khác, món nào cũng có ngày gặp", PlainFinds),
            ("Đồng ngoài đê: mua, trộm, trả, ngủ trọ, trèo chòi, đánh trống", PlainPeople),
            ("Đồng ngoài đê: cây đa và lò gạch, chọn khác thì để lại khác", PlainSmall),
            ("Đồng ngoài đê: chuyện ông giữ cống, mọi ngả trên ba kiểu thế giới", PlainCount),
            ("Đồng ngoài đê: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", PlainYears),
            ("Đồng ngoài đê: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", PlainWords),
            ("Đồng ngoài đê: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", PlainSaved),
            ("Bãi Vọng Triều: 60 thế giới, mọi mốc, ổ và hốc đều tới được, đất cao đất thấp đúng chỗ", CoastMaps),
            ("Bãi Vọng Triều: đi bộ qua cả bảy mốc trong giờ nước ròng, bản đồ ghi đủ", CoastWalk),
            ("Bãi Vọng Triều: nước lên xuống đúng nhịp, ngập sâu thì bị cuốn, có cách đứng lâu hơn", CoastTide),
            ("Bãi Vọng Triều: thú thức theo con nước, thua thì tỉnh lại ở chòi muối", CoastLairs),
            ("Bãi Vọng Triều: đồ giấu mỗi thế giới một khác, nước ngập thì không với tới", CoastFinds),
            ("Bãi Vọng Triều: mua, làm thuê, gỡ lưới, xác tàu, hải đăng", CoastPeople),
            ("Bãi Vọng Triều: chuyện trong lạch đước, chọn khác thì để lại khác", CoastCalf),
            ("Bãi Vọng Triều: chuyện dưới bậc đá, mọi ngả", CoastSteps),
            ("Bãi Vọng Triều: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", CoastYears),
            ("Bãi Vọng Triều: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", CoastWords),
            ("Bãi Vọng Triều: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", CoastSaved),
            ("Trấn Cầm Canh: 60 thế giới, mọi mốc và hốc đều tới được, lính tuần có đường đi", TownMaps),
            ("Trấn Cầm Canh: đi bộ qua cả tám mốc trong một buổi sáng, bản đồ ghi đủ", TownWalk),
            ("Trấn Cầm Canh: ngày, chạng vạng và đêm đúng nhịp, ai thức giờ nào đúng giờ ấy", TownHours),
            ("Trấn Cầm Canh: lính tuần thấy và nghe đúng tầm, tường che được, đồ mặc có tác dụng", TownWatch),
            ("Trấn Cầm Canh: bị đuổi thì chạy được, bị bắt thì trả giá tăng dần, sáng ra thì thôi", TownChase),
            ("Trấn Cầm Canh: đồ giấu mỗi thế giới một khác", TownFinds),
            ("Trấn Cầm Canh: mua, trộm, làm thuê, sân rối, đường tuần, xưởng đèn", TownPeople),
            ("Trấn Cầm Canh: chuyện trong nhà lưu thư, mọi ngả", TownStory),
            ("Trấn Cầm Canh: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", TownYears),
            ("Trấn Cầm Canh: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", TownWords),
            ("Trấn Cầm Canh: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", TownSaved),
            ("Linh mạch: 60 thế giới, linh nhãn nào cũng tới được và không chồng lên thứ khác", VeinMaps),
            ("Linh mạch: vọng khí tốn linh lực, thấy được linh nhãn, hết thì tắt", VeinGaze),
            ("Linh mạch: ngồi hút khí, mỗi vùng đóng mở một kiểu, hút xong phải chờ", VeinSit),
            ("Linh mạch: theo mạch đi giữa các linh nhãn đã ngồi", VeinWays),
            ("Linh mạch: đạp kiếm qua đồng và bãi, xuống đúng chỗ trống, cấm trong trấn", VeinRide),
            ("Linh mạch: so chiêu với ba tu sĩ, thua không mất gì, quà chỉ một lần", VeinBouts),
            ("Linh mạch: chuyện ba cây đinh, mọi ngả", VeinStory),
            ("Linh mạch: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", VeinYears),
            ("Linh mạch: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", VeinWords),
            ("Linh mạch: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", VeinSaved),
            ("Luyện đan: 60 thế giới, cây thuốc và lò nào cũng tới được", HerbMaps),
            ("Luyện đan: mỗi loại cây mở một kiểu, hái xong phải chờ", HerbPicking),
            ("Luyện đan: giữ lửa, tay chậm vẫn nấu được, ba lò ba tính", BrewFire),
            ("Luyện đan: mở nắp, bỏ lò, nổ lò, bị đánh, gió báo trước", BrewEnds),
            ("Luyện đan: mười cặp thuốc, cặp nào ra gì nhớ đúng cặp ấy", BrewPairs),
            ("Luyện đan: từng loại đan có tác dụng, hết giờ, độc đan", PillPowers),
            ("Luyện đan: bán đan, mỗi người mua một loại và phải chờ", PillSales),
            ("Luyện đan: chuyện ba cái lò, mọi ngả", KilnStory),
            ("Luyện đan: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", BrewYears),
            ("Luyện đan: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", BrewWords),
            ("Luyện đan: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", BrewSaved),
            ("Chuyến hàng: 60 thế giới, đường xe thông suốt, chỗ khuất tới được", HaulMaps),
            ("Chuyến hàng: xe đi hết đường, ba hôm một chuyến, tới nơi thì kệ đầy lên", HaulRuns),
            ("Chuyến hàng: chặn xe, đuổi thùng hay giữ người đều được, bỏ mặc thì mất", HaulRaids),
            ("Chuyến hàng: thiếu thì đắt, thừa thì rẻ, mua chỗ này bán chỗ kia", HaulPrices),
            ("Chuyến hàng: nhặt, xếp lại, lấy trộm, đền, vác nặng", HaulHands),
            ("Chuyến hàng: chuyện sau nét phấn, mọi ngả", HaulStory),
            ("Chuyến hàng: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", HaulYears),
            ("Chuyến hàng: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", HaulWords),
            ("Chuyến hàng: lấy trộm thùng rồi vẫn lưu được", HaulTheftSaved),
            ("Chuyến hàng: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", HaulSaved),
            ("Yêu thú lớn: 60 thế giới, chỗ nằm và dấu vết tới được, không chồng lên thứ khác", GreatMaps),
            ("Yêu thú lớn: hỏi người, lần từng dấu, dấu nguội thì hỏi lại", GreatTrail),
            ("Yêu thú lớn: gầm trước khi đánh, bỏ chạy được, vết thương còn đó", GreatMeeting),
            ("Yêu thú lớn: đòn nào cũng báo trước và tránh được", GreatBlows),
            ("Yêu thú lớn: hổ nấp cỏ, thuồng luồng lặn và mắc cạn, cáo hoá ba", GreatTricks),
            ("Yêu thú lớn: tay vụng, tay đều và người biết nết nó", GreatHunts),
            ("Yêu thú lớn: hạ hay tha, vùng đất đổi theo", GreatEnds),
            ("Yêu thú lớn: sau 1, 10 và 100 năm vẫn đủ người và đủ chữ", GreatYears),
            ("Yêu thú lớn: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", GreatWords),
            ("Yêu thú lớn: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", GreatSaved),
            ("Biển Mây: 60 thế giới, đảo nào cũng đứng được, cột gió không xê dịch đồng", SkyMaps),
            ("Biển Mây: không ai bước hay lướt ra khỏi mép đảo, thú cũng vậy, đạp kiếm thì thoát", SkyEdges),
            ("Biển Mây: luồng gió, linh lực, hạt linh khí, cú vọt, hết linh lực giữa trời thì rơi", SkyRide),
            ("Biển Mây: mây dông báo trước, đổi hướng thì né được, trúng thì không chết", SkyStorms),
            ("Biển Mây: diều mang thư chạy một lúc thì mỏi, đuổi là bắt được", SkyKites),
            ("Biển Mây: đua với hạc, thắng một lần có giày, mỗi ngày một lần có tiền", SkyRaceRun),
            ("Biển Mây: đồ giấu trên chín đảo nhỏ, nghỉ, ngồi, nhìn quanh, kệ hàng đầy lại", SkyFinds),
            ("Biển Mây: chuyện dài đi hết mọi nhánh", SkyStory),
            ("Biển Mây: bế quan 1, 10, 100 năm rồi lên lại", SkyYears),
            ("Biển Mây: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", SkyWords),
            ("Biển Mây: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", SkySaved),
            ("Trận cờ: sáu mươi thế giới, cờ và trại đứng đúng chỗ", FeudMaps),
            ("Hai phái: tới khi đã có người ngồi linh nhãn, cờ chặn người lạ", FeudBegins),
            ("Hai phái: tự tranh nhau, có tổn hao, có hồi kết", FeudGoesOn),
            ("Trận cờ: đọc lá sáng, chém lá bị khắc, chém sai thì bị dội", ArrayRead),
            ("Trận cờ: đo độ khó bằng tay máy", ArrayHard),
            ("Hai phái: làm khách khanh, phá trận, cắm cờ, trả thẻ", FeudGuest),
            ("Hai phái: cắm cờ riêng, giữ trận khi có người tới nhổ", FeudHeld),
            ("Hai phái: đi hết câu chuyện", FeudStory),
            ("Hai phái: sau một, mười, một trăm năm", FeudYears),
            ("Hai phái: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", FeudWords),
            ("Hai phái: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", FeudSaved),
            ("Nguyên Anh: đi ra, đi về, đứt sức, chỗ không ra được", SoulWalks),
            ("Nguyên Anh: thân bỏ trống có kẻ dòm, chém, hương, nhờ người trông", SoulEmptyBody),
            ("Nguyên Anh: chỗ đứng của chín người lạc, không đụng thế giới cũ", SoulSpots),
            ("Nguyên Anh: đưa đủ chín người về bằng tay máy", SoulLost),
            ("Nguyên Anh: nghe người sống nghĩ gì", SoulMinds),
            ("Nguyên Anh: chuyện dài đi hết mọi nhánh", SoulBorrower),
            ("Nguyên Anh: đòn chí mạng đánh văng hồn, mỗi ngày một lần", SoulThrownOut),
            ("Nguyên Anh: lôi kiếp thứ ba", SoulStorm),
            ("Nguyên Anh: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", SoulWords),
            ("Nguyên Anh: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", SoulSaved),
            ("Pháp thuật: mười pháp, pháp nào làm việc nấy", SpellsEach),
            ("Pháp thuật: tương sinh, tương khắc, vòng ngũ hành", SpellsFeed),
            ("Pháp thuật: thú thường mắc lừa bóng nước", SpellsLure),
            ("Pháp thuật: dùng nhiều thì thuần, mỗi pháp hai lối", SpellsRipen),
            ("Pháp thuật: đánh thú bằng tay máy, có phép và không phép", SpellFights),
            ("Ngộ đạo: mười chỗ ngồi trong 30 thế giới, không đụng thế giới cũ", InsightSpots),
            ("Ngộ đạo: theo đốm sáng bằng mắt nhanh, mắt chậm, sai giờ", InsightTrance),
            ("Ngộ đạo: ngồi lại để đổi lối", InsightGrows),
            ("Ngộ đạo: quán trà, đi hết mọi nhánh", TeaStory),
            ("Pháp thuật: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", SpellWords),
            ("Pháp thuật: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", SpellSaved),
            ("Linh thú: chỗ ở trong 30 thế giới, không đụng thế giới cũ", BeastSpots),
            ("Linh thú: làm quen bằng tay khéo, tay chậm, tay ẩu", BeastBonds),
            ("Linh thú: sai đánh, mỗi con một ngón, theo kịp chân người", BeastOrders),
            ("Linh thú: đánh hơi chỗ giấu đồ, dụ lính tuần", BeastNose),
            ("Linh thú: cho ăn, lớn, đặt tên, gọi và cho về", BeastCare),
            ("Linh thú: khoảnh sân trên đồng, đi hết mọi nhánh", BeastStory),
            ("Linh thú: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", BeastWords),
            ("Linh thú: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", BeastSaved),
            ("Loài mới: chỗ ở trong 20 thế giới, thế giới cũ không dời", KinSpots),
            ("Loài mới: làm quen ngựa và cóc", () => KinBonds(0, 2)),
            ("Loài mới: làm quen rùa và gà", () => KinBonds(2, 4)),
            ("Loài mới: làm quen hươu, tê tê, cá chép mây", () => KinBonds(4, 7)),
            ("Loài mới: sai đánh, mỗi con một ngón", KinOrders),
            ("Loài mới: độ thân lớn dần và đổi cách nó cư xử", KinTrust),
            ("Loài mới: thú tự tu, độ kiếp có người đứng thay", KinCrossing),
            ("Loài mới: cưỡi, ngón riêng, xuống, ngã, qua cổng", KinRides),
            ("Loài mới: mọi câu có chữ, sổ và trang, dữ liệu sai bị báo", KinWords),
            ("Loài mới: lưu và nạp, bản lưu trước vẫn mở", KinSaved),
            ("Thần thú: chỗ hiện và chỗ boss trong 12 thế giới", FaunaSpots),
            ("Thần thú: cơ duyên hiếm, con lớn kiêu, vận may sau khi hạ boss", RareLuck),
            ("Thần thú: làm quen cáo, kỳ lân, ngựa tám chân", () => RareBonds(0, 3)),
            ("Thần thú: làm quen phượng, thiên mã, bạch hổ, nguyệt lang", () => RareBonds(3, 7)),
            ("Thần thú: làm quen sư thứu, rồng, côn bằng", () => RareBonds(7, 10)),
            ("Thần thú: làm quen sáu màu cáo chín đuôi", () => RareBonds(10, 16)),
            ("Thần thú: làm quen bảy dáng rồng", () => RareBonds(16, 23)),
            ("Thần thú: làm quen huyền vũ, voi chín ngà, ngựa chín hồng mao, nghê", () => RareBonds(23, 27)),
            ("Thần thú: làm quen chim Lạc, lộc cửu sắc, vũ xà", () => RareBonds(27, 30)),
            ("Thần thú: nhân sư ra câu đố, sai thì mai quay lại, đúng ba câu được một điều", SphinxAsks),
            ("Thần thú: điều nhân sư báo trước xảy ra đúng ngày đúng chỗ", SphinxForesees),
            ("Thần thú: sai đánh, nuôi từ bé, cưỡi", RareSide),
            ("Thần thú: thú cưng tới ăn trên tay", PetsCome),
            ("Thần thú: thú hoang khắp năm vùng, sói và báo", WildLife),
            ("Thần thú: bốn boss giữ cơ duyên, gặp, hạ, mở", KeeperMeets),
            ("Thần thú: từng đòn của boss đều tránh được", KeeperBlows),
            ("Thần thú: boss hút và mọc lại đầu", KeeperTricks),
            ("Thần thú: đánh boss bằng tay máy", KeeperFights),
            ("Thần thú: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", FaunaWords),
            ("Thần thú: lưu và nạp, bản lưu trước vẫn mở", FaunaSaved),
            ("Yêu thú lớn: hang không dời theo chuyến xe bò", DensStayPut),
            ("Sơn môn: 40 ngọn núi, vách kín, bậc đá thông, đá trận tới được", MountMaps),
            ("Sơn môn: tìm đường lên, dựng cổng, người tới xin học", MountGate),
            ("Sơn môn: chia việc, gạo, thuốc, đói thì bỏ đi, vắng lâu thì lớn", MountDays),
            ("Sơn môn: sai xuống núi, có tin, có đứa phải đi đón", MountErrands),
            ("Sơn môn: buổi dạy của năm đệ tử, tay sát giờ và tay hấp tấp", Lessons),
            ("Sơn môn: đêm giữ núi, có người và không có người", Nights),
            ("Sơn môn: người vá bậc đá, đi hết mọi nhánh", MountStory),
            ("Sơn môn: sau một, mười, trăm năm", MountYears),
            ("Sơn môn: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", MountWords),
            ("Sơn môn: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", MountSaved),
            ("Minh giới: 40 bờ bên kia, trụ đèn tới được, lạch cạn trên đồng", NetherMaps),
            ("Minh giới: đường sang, đường về, tiền đò, ngã thì tỉnh ở chợ", NetherWay),
            ("Minh giới: đèn cầm tay, hơi ấm, trụ đèn", NetherLamp),
            ("Minh giới: kẻ quên tên, soi, che, lướt, chém, phần thưởng", NamelessMet),
            ("Minh giới: lời nhắn hai bờ, người trên đồi", NetherMessages),
            ("Minh giới: chuyện dài, đi hết mọi nhánh", NetherStory),
            ("Minh giới: dẫn đường qua chỗ tối, bốn kiểu tay", NetherEscort),
            ("Minh giới: sau một, mười, trăm năm", NetherYears),
            ("Minh giới: mọi câu có chữ, mọi hình đã vẽ, dữ liệu sai bị báo", NetherWords),
            ("Minh giới: lưu và nạp, bản lưu thật của phiên bản trước vẫn mở", NetherSaved),
            ("Thanh chiêu: lưu và nạp, bản lưu cũ vẫn mở, tên nút nhớ riêng", BarSaved),
            ("Tên thế lực: 10 seed, mỗi seed 30 nhà, không trùng, không lặp chữ", FactionNames),
            ("Tên: cùng seed cùng tên, đổi thứ tự tạo không đổi tên", NamesStable),
            ("Tên: 10 seed, mỗi seed 200 người, không trùng, không phạm danh sách tránh", NamesTenSeeds),
            ("Tên: anh em chung chữ thế hệ, con không phạm húy ba đời", NamesFamily),
            ("Tên: con nuôi, họ mẹ, họ kép", NamesAdopted),
            ("Tên: tên tác giả đặt được giữ, người sinh ra không trùng", NamesReserved),
            ("Tên: lưu, nạp, thêm kho từ, không ai bị đổi tên", NamesSaved),
            ("Tên: cạn kho thì dừng, trùng tên vẫn là hai người", NamesExhausted),
            ("Tên: đạo hiệu đổi, nhật ký xưa giữ tên cũ, người quen chưa hay thì gọi tên cũ", NamesOverTime),
            ("Tên: người lạ chỉ biết nghề, giả danh và trùng tên phân biệt bằng điều đã biết", NamesKnown),
            ("Tên: tìm không dấu và có dấu", NamesSearch),
            ("Tên: dữ liệu sai bị báo đúng chỗ", NamesBadData),
            ("200 trận ngẫu nhiên không vỡ quy tắc", RandomFights),
        };

        // "only <words>" runs the tests with those words in their name.
        if (args.Length > 2 && args[1] == "only") tests = Array.FindAll(tests, t => t.Item1.Contains(args[2]));
        // "part 1 3" runs every third test from the first, so three of these side by side run them all.
        if (args.Length > 3 && args[1] == "part") { int one = int.Parse(args[2]) - 1, of = int.Parse(args[3]); var mine = new List<(string, Action)>(); for (int i = one; i < tests.Length; i += of) mine.Add(tests[i]); tests = mine.ToArray(); }

        // Every test builds its own world, so they can run side by side. Results are printed in the listed order.
        var said = new string[tests.Length];
        int failed = 0;
        System.Threading.Tasks.Parallel.For(0, tests.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
        {
            var (name, run) = tests[i];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            try { run(); said[i] = "PASS  " + name + (clock.ElapsedMilliseconds > 1000 ? "  [" + clock.ElapsedMilliseconds + " ms]" : ""); }
            catch (Exception e) { System.Threading.Interlocked.Increment(ref failed); said[i] = "FAIL  " + name + "\n      " + (e is CheckFailed && args.Length < 3 ? e.Message : e.ToString()); }
        });
        foreach (string line in said) Console.WriteLine(line);
        Console.WriteLine($"\n{tests.Length - failed}/{tests.Length} đạt");
        return failed == 0 ? 0 : 1;
    }

    // ---- helpers ----

    static World New() => new World(tuning, wind);
    static CombatTuning Tuned(Action<CombatTuning> change) { CombatTuning t = CombatTuning.Parse(combatJson); change(t); return t; }
    static World Placed(Vec2 player, Vec2 duelist, Action<CombatTuning> change = null) =>
        new World(Tuned(t => { t.PlayerSpawn = player; t.DuelistSpawn = duelist; change?.Invoke(t); }), wind);
    static PlayerInput Aim(World w, Command press = Command.None, Vec2 move = default) => new PlayerInput { AimPoint = w.DuelistPos, Press = press, Move = move };

    static List<GameEvent> Run(World w, int ms, Func<World, PlayerInput> input = null)
    {
        var log = new List<GameEvent>();
        for (int t = 0; t < ms; t += World.TickMs) { w.Tick(input == null ? Aim(w) : input(w)); log.AddRange(w.Events); }
        return log;
    }

    static int Count(List<GameEvent> log, EventKind k) => log.Count(e => e.Kind == k);

    static List<GameEvent> RunUntil(World w, Func<World, bool> stop, Func<World, PlayerInput> input = null, int limitMs = 60000)
    {
        var log = new List<GameEvent>();
        for (int t = 0; t < limitMs; t += World.TickMs)
        {
            w.Tick(input == null ? Aim(w) : input(w));
            log.AddRange(w.Events);
            if (stop(w)) return log;
        }
        throw new CheckFailed("condition not reached in " + limitMs + " ms");
    }

    /// <summary>Beats a passive approach by slashing whenever possible.</summary>
    static PlayerInput Slasher(World w) => Aim(w, w.Action == PlayerAction.None && Vec2.Distance(w.PlayerPos, w.DuelistPos) < 1.5f ? Command.Slash : Command.None);

    /// <summary>Walks up to him and slashes, whatever he is doing.</summary>
    static PlayerInput Hunt(World w)
    {
        bool near = Vec2.Distance(w.PlayerPos, w.DuelistPos) < 1.4f;
        return Aim(w, near && w.Action == PlayerAction.None ? Command.Slash : Command.None, near ? Vec2.Zero : w.DuelistPos - w.PlayerPos);
    }

    static readonly Vec2 A = new Vec2(3, 2), Near = new Vec2(4.3f, 2);

    // ---- P0.1 ----

    static void StandStill()
    {
        // The spawns are just outside his sight, so nothing starts until the player walks in.
        World w = New();
        Equal(0, Run(w, 3000).Count, "events before anyone moves");
        RunUntil(w, x => x.Duelist == DuelistState.Chase, x => Aim(x, Command.None, new Vec2(1, 0)));
        var log = RunUntil(w, x => !x.PlayerAlive);
        Equal(4, Count(log, EventKind.PlayerHit), "hits");
        Equal(1, Count(log, EventKind.PlayerDied), "death events");
        Equal(0, w.PlayerHp, "hp");
        Equal("player_died", w.LastFight.Outcome, "result");
        Equal(0, Count(Run(w, 5000), EventKind.PlayerHit), "hits after death");
    }

    static void FourSlashes()
    {
        World w = Placed(A, Near);
        var log = RunUntil(w, x => !x.DuelistAlive, Slasher);
        Equal(4, Count(log, EventKind.DuelistHit), "hits");
        Equal(1, Count(log, EventKind.DuelistDied), "death events");
        Equal("player_won", w.LastFight.Outcome, "result");
        Equal(0, Count(Run(w, 3000, x => Aim(x, Command.Slash)), EventKind.DuelistHit), "hits on a corpse");
    }

    static void OneHitPerSlash()
    {
        World w = Placed(A, Near);
        var log = Run(w, 10, x => Aim(x, Command.Slash));
        log.AddRange(Run(w, 600));
        Equal(1, Count(log, EventKind.SlashReleased), "slashes");
        Equal(1, Count(log, EventKind.DuelistHit), "hits");
        Equal(60, w.DuelistHp, "hp");
    }

    static void SlashMisses()
    {
        World w = Placed(A, Near, t => t.DuelistSpeed = 0);
        var log = Run(w, 200, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(-3, 0), Press = x.TimeMs == 0 ? Command.Slash : Command.None });
        Equal(1, Count(log, EventKind.SlashReleased), "slash");
        Equal(0, Count(log, EventKind.DuelistHit), "hit behind the back");
        w = Placed(A, new Vec2(4.61f, 2), t => { t.DuelistSpeed = 0; t.DuelistStartRange = 0.1f; });
        Equal(0, Count(Run(w, 200, x => Aim(x, Command.Slash)), EventKind.DuelistHit), "hit at 1.61");
        w = Placed(A, new Vec2(4.59f, 2), t => { t.DuelistSpeed = 0; t.DuelistStartRange = 0.1f; });
        Equal(1, Count(Run(w, 200, x => Aim(x, x.TimeMs == 0 ? Command.Slash : Command.None)), EventKind.DuelistHit), "hit at 1.59");
    }

    static void TelegraphTiming()
    {
        World w = Placed(A, Near);
        var log = Run(w, 6000);
        long start = log.First(e => e.Kind == EventKind.TelegraphStarted).TimeMs;
        long locked = log.First(e => e.Kind == EventKind.TelegraphLocked).TimeMs;
        long strike = log.First(e => e.Kind == EventKind.DuelistStruck).TimeMs;
        Equal(400L, locked - start, "lock time");
        Equal(650L, strike - start, "strike time");
        long second = log.Where(e => e.Kind == EventKind.TelegraphStarted).ElementAt(1).TimeMs;
        Check(second - strike >= 900, "recovery was " + (second - strike));

        // Facing follows the player before the lock and stays put after it.
        w = Placed(A, Near);
        RunUntil(w, x => x.DuelistLocked);
        Vec2 facing = w.DuelistFacing;
        Run(w, 200, x => new PlayerInput { AimPoint = x.DuelistPos, Move = new Vec2(0, 1) });
        Equal(facing, w.DuelistFacing, "locked facing");
    }

    /// <summary>Player is cornered against the wall, so only timing decides whether the dash works.</summary>
    static List<GameEvent> DashBeforeStrike(int dashStartsMsBeforeStrike)
    {
        World w = Placed(new Vec2(0.3f, 2), new Vec2(1.5f, 2));
        RunUntil(w, x => x.Duelist == DuelistState.Telegraph);
        long strike = w.DuelistStateMs + tuning.TelegraphMs;
        return RunUntil(w, x => x.TimeMs >= strike, x => Aim(x, x.TimeMs + World.TickMs == strike - dashStartsMsBeforeStrike ? Command.Dash : Command.None, new Vec2(-1, 0)));
    }

    static void DashOnTime()
    {
        var log = DashBeforeStrike(80);
        Equal(1, Count(log, EventKind.PlayerEvaded), "evades");
        Equal(0, Count(log, EventKind.PlayerHit), "hits");
    }

    static void DashWrongTime()
    {
        Equal(1, Count(DashBeforeStrike(400), EventKind.PlayerHit), "too early");
        Equal(1, Count(DashBeforeStrike(10), EventKind.PlayerHit), "too late");
    }

    static void DashWindowEdges()
    {
        Equal(1, Count(DashBeforeStrike(20), EventKind.PlayerHit), "20 ms");
        Equal(1, Count(DashBeforeStrike(30), EventKind.PlayerEvaded), "30 ms");
        Equal(1, Count(DashBeforeStrike(120), EventKind.PlayerEvaded), "120 ms");
        Equal(1, Count(DashBeforeStrike(130), EventKind.PlayerHit), "130 ms");
    }

    static void DashDistanceAndCooldown()
    {
        World w = Placed(A, new Vec2(16, 8), t => t.DuelistSight = 0);
        var log = Run(w, 1400, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Press = Command.Dash });
        Check(Math.Abs(w.PlayerPos.X - A.X - 4.4f) < 0.01f, "two dashes moved " + (w.PlayerPos.X - A.X));
        var starts = log.Where(e => e.Kind == EventKind.DashStarted).Select(e => e.TimeMs).ToList();
        Equal(2, starts.Count, "dashes");
        Equal(1200L, starts[1] - starts[0], "cooldown");
    }

    static void DashDoesNotCrossColumn()
    {
        Column c = tuning.Columns[0];
        for (float offset = -0.7f; offset <= 0.7f; offset += 0.1f)
        {
            World w = Placed(c.Position + new Vec2(-1.2f, offset), new Vec2(16, 1), t => t.DuelistSight = 0);
            for (int i = 0; i < 30; i++)
            {
                w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Press = i == 0 ? Command.Dash : Command.None });
                Check(Vec2.Distance(w.PlayerPos, c.Position) >= c.Radius + tuning.PlayerRadius - 1e-3f, "inside the column at offset " + offset);
            }
            if (Math.Abs(offset) < 0.05f) Check(w.PlayerPos.X < c.Position.X, "crossed a column head-on");
        }
    }

    static void BehindColumn()
    {
        Column c = tuning.Columns[0];
        // Both stand still on opposite sides, within strike range, so only the column can stop the blow.
        World w = Placed(c.Position + new Vec2(-0.76f, 0), c.Position + new Vec2(0.81f, 0), t => t.DuelistSpeed = 0);
        var log = Run(w, 5000, x => Aim(x, Command.Slash));
        Equal(DuelistState.Idle, w.Duelist, "he saw through the column");
        Equal(0, Count(log, EventKind.DuelistHit), "slash went through the column");
        Check(Count(log, EventKind.PlayerSlashBlocked) > 0, "blocked slash was not reported");

        // He starts the blow in the open, then the player steps behind the column.
        w = Placed(c.Position + new Vec2(-0.55f, 0.75f), c.Position + new Vec2(0.55f, 0.75f), t => t.DuelistSpeed = 0);
        log = RunUntil(w, x => x.Duelist == DuelistState.Recover, x => Aim(x, Command.None, x.PlayerPos.Y > c.Position.Y - 0.1f ? new Vec2(-0.25f, -1) : Vec2.Zero));
        Equal(1, Count(log, EventKind.TelegraphStarted), "telegraph");
        Equal(0, Count(log, EventKind.PlayerHit), "hit through the column");
        Equal(1, Count(log, EventKind.StrikeBlockedByColumn), "blocked strike");
    }

    static void DiagonalAndBounds()
    {
        World w = Placed(A, new Vec2(16, 8), t => t.DuelistSight = 0);
        Run(w, 1000, x => new PlayerInput { Move = new Vec2(1, 1), AimPoint = x.PlayerPos + new Vec2(1, 0) });
        Check(Math.Abs(Vec2.Distance(A, w.PlayerPos) - 4f) < 0.02f, "diagonal speed " + Vec2.Distance(A, w.PlayerPos));
        Run(w, 20000, x => new PlayerInput { Move = new Vec2(-1, 1), AimPoint = x.PlayerPos });
        Check(w.PlayerPos.X >= tuning.PlayerRadius - 1e-3f && w.PlayerPos.Y <= tuning.WaterEdgeY - tuning.PlayerRadius + 1e-3f, "left the yard: " + w.PlayerPos);
        Run(w, 100, x => new PlayerInput { Move = new Vec2(float.NaN, 1), AimPoint = new Vec2(float.PositiveInfinity, 0) });
        Check(w.PlayerPos.IsFinite && w.PlayerFacing.IsFinite, "NaN input leaked into the state");
    }

    static string Log(List<GameEvent> log) => string.Join("\n", log);

    static void RestartThreeTimes()
    {
        string first = null;
        for (int i = 0; i < 3; i++)
        {
            string log = Log(Run(Placed(A, new Vec2(5.5f, 2)), 12000, Scripted));
            if (first == null) first = log;
            Check(log.Length > 200, "log is nearly empty");
            Equal(first, log, "run " + (i + 1));
        }
    }

    static void InputBuffer()
    {
        World w = Placed(A, new Vec2(16, 8), t => t.DuelistSight = 0);
        var log = Run(w, 600, x => Aim(x, x.TimeMs == 0 || x.TimeMs == 200 ? Command.Slash : Command.None));
        Equal(2, Count(log, EventKind.SlashReleased), "press 100 ms before the end");
        w = Placed(A, new Vec2(16, 8), t => t.DuelistSight = 0);
        log = Run(w, 600, x => Aim(x, x.TimeMs == 0 || x.TimeMs == 90 ? Command.Slash : Command.None));
        Equal(1, Count(log, EventKind.SlashReleased), "press 210 ms before the end");
    }

    // ---- P0.2 ----

    static PlayerInput Throw(World w) => Aim(w, w.TimeMs == 0 ? Command.Skill : Command.None);

    static void ReturningWindBasics()
    {
        World w = Placed(A, new Vec2(6, 2), t => t.DuelistSpeed = 0);
        var log = Run(w, 1500, Throw);
        var hits = log.Where(e => e.Kind == EventKind.DuelistHit).ToList();
        Equal(2, hits.Count, "hits");
        Equal("returning_wind.out", hits[0].Tag, "first leg");
        Equal("returning_wind.back", hits[1].Tag, "second leg");
        Equal(80 - 24, w.DuelistHp, "hp");
        long started = log.First(e => e.Kind == EventKind.CastStarted).TimeMs, thrown = log.First(e => e.Kind == EventKind.SwordThrown).TimeMs;
        Equal(240L, thrown - started, "windup");
        Equal(1, Count(log, EventKind.SwordCaught), "caught");
        Check(Math.Abs(log.First(e => e.Kind == EventKind.SwordTurned).Position.X - (A.X + 6)) < 0.02f, "range");
        log = Run(w, 1500, x => Aim(x, Command.Skill));
        Check(log.Any(e => e.Kind == EventKind.CommandRefused && e.Tag == "cooldown"), "cooldown not reported");
        Equal(thrown + 2600, log.First(e => e.Kind == EventKind.CastStarted).TimeMs, "next cast");
    }

    static void SwordReturnsToMovedPlayer()
    {
        // Thrown past the enemy; only stepping aside makes the way back cut him.
        World Setup() => Placed(A, new Vec2(6, 3.2f), t => t.DuelistSpeed = 0);
        PlayerInput Still(World x) => new PlayerInput { AimPoint = new Vec2(20, 2), Press = x.TimeMs == 0 ? Command.Skill : Command.None };
        PlayerInput Step(World x) { PlayerInput i = Still(x); if (x.Sword != SwordLeg.None) i.Move = new Vec2(0, 1); return i; }
        Equal(0, Count(Run(Setup(), 2500, Still), EventKind.DuelistHit), "standing still");
        var log = Run(Setup(), 2500, Step);
        Equal(1, Count(log, EventKind.DuelistHit), "after stepping aside");
        Equal("returning_wind.back", log.First(e => e.Kind == EventKind.DuelistHit).Tag, "leg");
    }

    static void NoSlashWhileSwordAway()
    {
        World w = Placed(A, new Vec2(16, 8), t => t.DuelistSight = 0);
        RunUntil(w, x => x.Sword != SwordLeg.None, Throw);
        var log = RunUntil(w, x => x.Sword == SwordLeg.None, x => Aim(x, Command.Slash));
        Equal(0, Count(log, EventKind.SlashStarted), "slashes");
        Check(log.Any(e => e.Kind == EventKind.CommandRefused && e.Tag == "sword_away"), "refusal not reported");
    }

    static void SwordStopsAtColumn()
    {
        Column c = tuning.Columns[0];
        World w = Placed(c.Position + new Vec2(-3, 0), c.Position + new Vec2(1.5f, 0), t => t.DuelistSight = 0);
        var log = Run(w, 2000, Throw);
        Check(log.First(e => e.Kind == EventKind.SwordTurned).Position.X < c.Position.X, "sword passed the column");
        Equal(0, Count(log, EventKind.DuelistHit), "hits");
        Equal(1, Count(log, EventKind.SwordCaught), "caught");
    }

    static void CastInterrupted()
    {
        World w = Placed(new Vec2(0.3f, 2), new Vec2(1.5f, 2));
        RunUntil(w, x => x.Duelist == DuelistState.Telegraph);
        long strike = w.DuelistStateMs + 650;
        var log = RunUntil(w, x => x.TimeMs >= strike + 400, x => Aim(x, x.TimeMs == strike - 100 ? Command.Skill : Command.None));
        Equal(1, Count(log, EventKind.CastInterrupted), "interrupts");
        Equal(0, Count(log, EventKind.SwordThrown), "throws");
        Equal(60000, w.QiMilli, "qi");
        Equal(0L, w.SkillReadyMs, "cooldown");
    }

    static void QiRegen()
    {
        World w = Placed(A, new Vec2(16, 8), t => t.DuelistSight = 0);
        RunUntil(w, x => x.Sword != SwordLeg.None, Throw);
        Equal(48000, w.QiMilli, "after cast");
        Run(w, 990);
        Equal(48000, w.QiMilli, "during the delay");
        Run(w, 1000);
        Equal(52000, w.QiMilli, "one second later");
        Run(w, 20000);
        Equal(60000, w.QiMilli, "cap");
    }

    /// <summary>A fixed fight that uses every command. It depends on world state only.</summary>
    static PlayerInput Scripted(World w)
    {
        long t = w.TimeMs;
        Command c = t % 900 == 300 ? Command.Slash : t % 2700 == 600 ? Command.Skill : t % 1700 == 1000 ? Command.Dash : Command.None;
        return Aim(w, c, new Vec2((float)Math.Sin(t / 700.0), (float)Math.Cos(t / 500.0)));
    }

    static void CosmeticsDoNotChangeCombat()
    {
        CosmeticCatalog cat = CosmeticCatalog.Parse(cosmeticJson, abilities);
        string first = null;
        foreach (SkillSkin skin in cat.Skins)
            foreach (AppearancePart outer in cat.Parts.Where(p => p.Slot == "outer"))
            {
                var s = new GameSession { World = Placed(A, new Vec2(5.5f, 2)), Appearance = new AppearanceRecipe { ReturningWindSkinId = skin.Id, OuterId = outer.Id } };
                int tick = 0;
                var log = Run(s.World, 15000, x =>
                {
                    // Change clothes in the middle of actions too.
                    if (++tick % 37 == 0) { s.Appearance.OuterId = cat.NextPart("outer", s.Appearance.OuterId); s.Appearance.HairId = cat.NextPart("hair", s.Appearance.HairId); }
                    return Scripted(x);
                });
                string text = Log(log) + s.World.PlayerHp + "/" + s.World.DuelistHp + "/" + s.World.QiMilli;
                foreach (EventKind k in new[] { EventKind.SwordThrown, EventKind.DuelistHit, EventKind.PlayerHit, EventKind.DashStarted })
                    Check(Count(log, k) > 0, "script never produced " + k);
                first = first ?? text;
                Equal(first, text, skin.Id + " + " + outer.Id);
            }
        // The guarantee is structural: the world has no member that mentions appearance.
        Check(!typeof(World).GetFields((System.Reflection.BindingFlags)62).Any(f => f.FieldType == typeof(AppearanceRecipe) || f.FieldType == typeof(CosmeticCatalog)), "World references appearance");
    }

    static void SkinWithDamageRejected()
    {
        string bad = cosmeticJson.Replace("\"trailId\": \"trail.ink_fish\"", "\"damage\": 99, \"trailId\": \"trail.ink_fish\"");
        Check(bad != cosmeticJson, "test text did not change");
        string message = Throws<DataException>(() => CosmeticCatalog.Parse(bad, abilities), "skin with damage").Message;
        Check(message.Contains("skillSkins[0].damage"), message);
    }

    static void BadDataReported()
    {
        void Bad(string from, string to, string mustMention)
        {
            Check(combatJson.Contains(from), "no such text: " + from);
            string m = Throws<DataException>(() => CombatTuning.Parse(combatJson.Replace(from, to)), to).Message;
            Check(m.Contains(mustMention), m);
        }
        Bad("\"telegraphMs\": 650", "\"telegraphMs\": 655", "telegraphMs");
        Bad("\"speed\": 4", "\"speed\": -4", "player.speed");
        Bad("\"cooldownMs\": 1200", "\"cooldwonMs\": 1200", "cooldownMs");
        Bad("\"playerSpawn\": {\"x\": 3.5, \"y\": 3.2}", "\"playerSpawn\": {\"x\": 7, \"y\": 5.2}", "playerSpawn");
        string skin = cosmeticJson.Replace("\"abilityId\": \"sword.returning_wind\"", "\"abilityId\": \"sword.gone\"");
        Check(Throws<DataException>(() => CosmeticCatalog.Parse(skin, abilities), "unknown ability").Message.Contains("sword.gone"), "message");
        string twice = cosmeticJson.Replace("snow_crane\"", "ink_tide\"");
        Check(Throws<DataException>(() => CosmeticCatalog.Parse(twice, abilities), "duplicate id").Message.Contains("duplicate"), "message");
        foreach (string s in new[] { "", "{", "{\"a\":1,}", "[1 2]", "{\"a\":1}x", "\"\\q\"", "1e999", "{\"a\":1,\"a\":2}", new string('[', 5000) })
            Throws<DataException>(() => Json.Parse(s), "JSON " + s.Substring(0, Math.Min(8, s.Length)));
    }

    // ---- P0.3 ----

    static World Killed(Vec2 player, Vec2 duelist)
    {
        World w = Placed(player, duelist);
        RunUntil(w, x => !x.DuelistAlive, Slasher);
        RunUntil(w, x => x.IsSafePoint);
        return w;
    }

    static void FerrymanSaw()
    {
        World w = Killed(new Vec2(3, 5), new Vec2(4.3f, 5));
        Equal(1, w.FerrymanMemories.Count, "memories");
        NpcMemory m = w.FerrymanMemories[0];
        Equal("saw_kill", m.Kind, "kind");
        Equal(World.PlayerId, m.SubjectId, "who");
        Equal(World.DuelistId, m.ObjectId, "victim");
        Equal("talk.luc_nghi.saw_kill", TalkLines.Key("luc_nghi", w.FerrymanMemories), "line");
        Equal("talk.luc_nghi.waiting", TalkLines.Key("luc_nghi", New().FerrymanMemories), "line before the fight");
    }

    static void FerrymanHeard()
    {
        // Far outside her sight, and a second case hidden by a column.
        World far = Killed(new Vec2(14, 2), new Vec2(15.3f, 2));
        World hidden = new World(Tuned(t => { t.PlayerSpawn = new Vec2(8.2f, 4.4f); t.DuelistSpawn = new Vec2(8.6f, 3.6f); t.DuelistSpeed = 0; t.FerrymanSpot = new Vec2(5.4f, 6.4f); t.FerrymanSight = 20; }), wind);
        RunUntil(hidden, x => !x.DuelistAlive, Slasher);
        foreach (World w in new[] { far, hidden })
        {
            Equal(1, w.FerrymanMemories.Count, "memories");
            Equal("heard", w.FerrymanMemories[0].Source, "source");
            Equal(null, w.FerrymanMemories[0].SubjectId, "she named someone she never saw");
            Equal("talk.luc_nghi.heard_fight", TalkLines.Key("luc_nghi", w.FerrymanMemories), "line");
        }
        World deaf = Placed(new Vec2(14, 2), new Vec2(15.3f, 2), t => t.FerrymanHearing = 1);
        RunUntil(deaf, x => !x.DuelistAlive, Slasher);
        Equal(0, deaf.FerrymanMemories.Count, "knowledge from nowhere");
    }

    // ---- the lamp at Ben Tro ----

    static readonly Vec2 LampSpot = new Vec2(8.6f, 7.4f);

    /// <summary>Player beside the lamp, lamp just put out by a slash, duelist watching from a few steps away.</summary>
    static World LampOut(Vec2 duelist, List<GameEvent> log = null)
    {
        World w = Placed(LampSpot, duelist);
        var l = RunUntil(w, x => !x.LampLit, x => new PlayerInput { AimPoint = tuning.Lamp, Press = x.TimeMs == 0 ? Command.Slash : Command.None });
        log?.AddRange(l);
        return w;
    }

    static PlayerInput Idle(World w) => new PlayerInput { AimPoint = tuning.Lamp };

    static void LampDistracts()
    {
        var log = new List<GameEvent>();
        World w = LampOut(new Vec2(12.5f, 7), log);
        log.AddRange(RunUntil(w, x => x.LampLit, Idle));
        Equal(1, Count(log, EventKind.DuelistLeftForLamp), "left the fight");
        Equal(0, Count(log, EventKind.TelegraphStarted), "attacks while the lamp was out");
        Equal(World.DuelistId, log.First(e => e.Kind == EventKind.LampLit).Tag, "who lit it");
        Equal(2000L, log.First(e => e.Kind == EventKind.LampLit).TimeMs - log.First(e => e.Kind == EventKind.LampTendStarted).TimeMs, "time to light");
        Equal(1, Count(RunUntil(w, x => x.Wounds.Count > 0, Idle), EventKind.PlayerHit), "back to the fight");

        // Out of his sight he cannot know the lamp went out.
        w = Placed(LampSpot, new Vec2(12.5f, 1), t => t.DuelistSight = 3);
        RunUntil(w, x => !x.LampLit, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Slash });
        Equal(0, Count(Run(w, 3000, Idle), EventKind.DuelistLeftForLamp), "knew about a lamp he could not see");
    }

    static World Peace()
    {
        World w = LampOut(new Vec2(12.5f, 7));
        RunUntil(w, x => x.Duelist == DuelistState.Peace, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Tend }, 5000);
        return w;
    }

    static void LampPeace()
    {
        World w = Peace();
        Check(w.LampLit && w.IsSafePoint, "lamp lit and safe");
        Equal("made_peace", w.LastFight.Outcome, "result");
        Equal("talk.luc_nghi.saw_peace", TalkLines.Key("luc_nghi", w.FerrymanMemories), "line");
        Equal(0, Count(Run(w, 10000, Idle), EventKind.TelegraphStarted), "attacks after peace");
        // Cutting him down afterwards is remembered as such.
        RunUntil(w, x => !x.DuelistAlive, Hunt);
        Check(w.DuelistBetrayed, "not betrayed");
        Equal("talk.luc_nghi.saw_struck_unready", TalkLines.Key("luc_nghi", w.FerrymanMemories), "line after");
        Equal("player_won", w.LastFight.Outcome, "result after");
    }

    static void LampBetrayal()
    {
        World w = LampOut(new Vec2(12.5f, 7));
        RunUntil(w, x => x.Duelist == DuelistState.TendLamp, Idle);
        var log = RunUntil(w, x => x.DuelistBetrayed, Hunt);
        Check(w.Duelist == DuelistState.Chase || w.Duelist == DuelistState.Telegraph, "he did not turn to fight: " + w.Duelist);
        Check(!w.LampLit, "lamp lit by itself");
        Equal(1, w.FerrymanMemories.Count, "memories");
        // From now on neither the dark lamp nor lighting it stops him.
        log = RunUntil(w, x => x.Wounds.Count > 0, Idle);
        Equal(0, Count(log, EventKind.DuelistLeftForLamp), "turned his back twice");
        RunUntil(w, x => x.LampLit, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Tend, Move = x.Action == PlayerAction.TendLamp ? Vec2.Zero : (tuning.Lamp - x.PlayerPos) * 0.5f }, 20000);
        Check(w.Duelist != DuelistState.Peace, "made peace after being cut from behind");
    }

    static void LampIgnored()
    {
        World w = Placed(A, new Vec2(5.5f, 2));
        var log = Run(w, 12000, Scripted);
        Check(w.LampLit && !log.Any(e => e.Kind >= EventKind.LampOut), "lamp took part in a fight that never touched it");
    }

    static void LampSameThrow()
    {
        // He stands between the player and the lamp, so the way back cuts him after the light is gone.
        World w = Placed(new Vec2(5.5f, 7.6f), new Vec2(8.2f, 7.9f), t => t.DuelistSpeed = 0);
        var log = RunUntil(w, x => x.TimeMs > 300 && x.Sword == SwordLeg.None, x => new PlayerInput { AimPoint = tuning.Lamp, Press = x.TimeMs == 0 ? Command.Skill : Command.None });
        Equal(1, Count(log, EventKind.LampOut), "lamp out");
        Equal(2, Count(log, EventKind.DuelistHit), "hits");
        Check(!w.DuelistBetrayed && w.Duelist == DuelistState.ToLamp, "counted as a stab in the back");
    }

    static void LampTogether()
    {
        int peace = 0, fight = 0;
        for (int wait = 0; wait <= 2400; wait += World.TickMs)
        {
            World w = LampOut(new Vec2(11, 7));
            RunUntil(w, x => x.Duelist == DuelistState.TendLamp, Idle);
            Run(w, wait, Idle);
            bool lit = w.LampLit;
            var log = Run(w, 1010, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Tend });
            Equal(0, Count(log, EventKind.LampOut), "lamp went out, player " + wait + " ms behind him");
            Check(w.LampLit, "lamp still dark, player " + wait + " ms behind him");
            Equal(lit ? 0 : 1, Count(log, EventKind.LampLit), "lit more than once, player " + wait + " ms behind him");
            if (w.Duelist == DuelistState.Peace) peace++; else fight++;
        }
        Check(peace > 90 && fight > 90, "peace " + peace + ", fight " + fight);
    }

    static void LampGuarded()
    {
        foreach (Command blow in new[] { Command.Slash, Command.Skill })
        {
            World w = Peace();
            Run(w, 4000, Idle);
            Check(Vec2.Distance(w.DuelistPos, tuning.Lamp) <= 1.2f, "he does not stand by the lamp: " + w.DuelistPos);
            int hp = w.DuelistHp;
            bool done = false;
            var log = Run(w, 3000, x => { var i = new PlayerInput { AimPoint = tuning.Lamp, Press = done ? Command.None : blow }; done = true; return i; });
            Equal(1, Count(log, EventKind.DuelistCaughtBlow), blow + ": caught");
            Check(w.LampLit && w.Duelist == DuelistState.Peace && w.DuelistHp == hp && !w.DuelistBetrayed, blow + ": one stray blow broke the peace");
            Equal(0, Count(log, EventKind.LampOut) + Count(log, EventKind.DuelistHit), blow + ": did something anyway");
            RunUntil(w, x => x.DuelistBetrayed, Hunt);
            Check(w.DuelistHp < hp && w.LastFight == null, blow + ": the second blow did not count");
        }
    }

    static void LampOutAfterPeace()
    {
        World w = Peace();
        w.DuelistWarned = true;
        var log = RunUntil(w, x => !x.LampLit, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Skill });
        log.AddRange(RunUntil(w, x => x.Duelist == DuelistState.ToLamp || x.Duelist == DuelistState.TendLamp, Idle));
        Check(!w.IsSafePoint && w.LastFight == null, "still counted as peace in the dark");
        RunUntil(w, x => x.Duelist == DuelistState.Peace, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Tend }, 5000);
        Equal("made_peace", w.LastFight.Outcome, "result");
        Equal(1, w.FerrymanMemories.Count(m => m.Kind == "saw_peace"), "same peace remembered twice");
    }

    static void LampSaved() => WithStore(store =>
    {
        World w = Peace();
        store.Save(new GameSession { World = w });
        World b = store.Load().Session.World;
        Equal(DuelistState.Peace, b.Duelist, "peace");
        Equal("talk.luc_nghi.saw_peace", TalkLines.Key("luc_nghi", b.FerrymanMemories), "memory");
        Equal(0, Count(Run(b, 5000, Idle), EventKind.TelegraphStarted), "attacks after load");
        w = LampOut(new Vec2(12.5f, 7));
        RunUntil(w, x => x.Duelist == DuelistState.TendLamp, Idle);
        RunUntil(w, x => !x.DuelistAlive, Hunt);
        RunUntil(w, x => x.IsSafePoint, Idle);
        store.Save(new GameSession { World = w });
        b = store.Load().Session.World;
        Check(!b.LampLit && b.DuelistBetrayed && !b.DuelistAlive, "lamp, grudge or death lost");
        // A dead man lights nothing. The player still can.
        Run(b, 5000, Idle);
        Check(!b.LampLit, "lamp lit by a corpse");
    });

    static string TempSave()
    {
        string dir = Path.Combine(Path.GetTempPath(), "vandao-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "slot1.json");
    }

    static void WithStore(Action<SaveStore> body)
    {
        string path = TempSave();
        try { body(new SaveStore(path, tuning, wind)); }
        finally { Directory.Delete(Path.GetDirectoryName(path), true); }
    }

    static GameSession Finished()
    {
        World w = Placed(new Vec2(3, 5), new Vec2(4.3f, 5));
        RunUntil(w, x => x.Wounds.Count == 1);
        RunUntil(w, x => !x.DuelistAlive, Slasher);
        RunUntil(w, x => x.IsSafePoint);
        return new GameSession { World = w, Appearance = new AppearanceRecipe { OuterId = "outer.wide_sleeve", HairId = "hair.topknot", ReturningWindSkinId = "skin.returning_wind.snow_crane" } };
    }

    static void SaveRoundTrip() => WithStore(store =>
    {
        Equal(null, store.Load(), "empty slot");
        GameSession a = Finished();
        store.Save(a);
        LoadResult r = store.Load();
        World b = r.Session.World;
        Check(!r.FromBackup, "came from backup");
        Equal(SaveCodec.Write(a), SaveCodec.Write(r.Session), "state");
        Equal(75, b.PlayerHp, "hp");
        Equal(1, b.Wounds.Count, "wounds");
        Equal(false, b.DuelistAlive, "duelist came back");
        Equal("player_won", b.LastFight.Outcome, "result");
        Equal(1, b.LastFight.HitsTaken, "hits taken");
        Equal("outer.wide_sleeve", r.Session.Appearance.OuterId, "outfit");
        Equal("talk.luc_nghi.saw_kill", TalkLines.Key("luc_nghi", b.FerrymanMemories), "memory");
        // Both copies must also behave the same from here on.
        Equal(Log(Run(a.World, 5000, Scripted)), Log(Run(b, 5000, Scripted)), "future");
        Equal(1, b.FerrymanMemories.Count, "memory duplicated after load");
    });

    static void SaveAnyFacing()
    {
        for (int i = 0; i < 2000; i++)
        {
            World w = New();
            w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2((float)Math.Cos(i * 0.37) * 3, (float)Math.Sin(i * 0.37) * 3) });
            string text = SaveCodec.Write(new GameSession { World = w });
            Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind)), "aim " + i);
        }
    }

    static void NoSaveInCombat() => WithStore(store =>
    {
        World w = Placed(A, Near);
        Run(w, 50);
        Check(!w.IsSafePoint, "fight counted as safe");
        Throws<InvalidOperationException>(() => store.Save(new GameSession { World = w }), "save in combat");
        Check(!File.Exists(store.MainPath) && !File.Exists(store.TempPath), "files left behind");
    });

    static void CorruptSaveUsesBackup() => WithStore(store =>
    {
        GameSession old = Finished();
        store.Save(old);
        GameSession newer = Finished();
        newer.Appearance.HairId = "hair.loose_long";
        store.Save(newer);
        File.WriteAllText(store.MainPath, File.ReadAllText(store.MainPath).Substring(0, 300));
        LoadResult r = store.Load();
        Check(r.FromBackup && r.Problem != null, "backup not reported");
        Equal("hair.topknot", r.Session.Appearance.HairId, "backup content");
        string backup = File.ReadAllText(store.BackupPath);
        store.Save(newer);
        Equal(backup, File.ReadAllText(store.BackupPath), "damaged file replaced the good backup");
        Equal("hair.loose_long", store.Load().Session.Appearance.HairId, "main repaired");
        File.WriteAllText(store.MainPath, "x");
        File.WriteAllText(store.BackupPath, "");
        Throws<DataException>(() => store.Load(), "both files damaged");
    });

    static void NewerSaveProtected() => WithStore(store =>
    {
        store.Save(Finished());
        store.Save(Finished());
        string future = File.ReadAllText(store.MainPath).Replace("\"schema\": " + SaveCodec.Schema, "\"schema\": " + (SaveCodec.Schema + 1));
        Check(future != File.ReadAllText(store.MainPath), "the test did not change the schema");
        File.WriteAllText(store.MainPath, future);
        Throws<NewerSaveException>(() => store.Load(), "load");
        Throws<NewerSaveException>(() => store.Save(Finished()), "save");
        Equal(future, File.ReadAllText(store.MainPath), "newer save changed");
    });

    /// <summary>Saves before the ninth kind only knew hair and clothes.</summary>
    static void Bodiless(Dictionary<string, object> map)
    {
        map.Remove("wilds"); map.Remove("seclusion");
        Check(map.Remove("items") && map.Remove("arts"), "no things to take out");
        var a = (Dictionary<string, object>)map["appearance"];
        foreach (string k in new[] { "sexId", "faceId", "skinId", "buildId", "coversRobe", "hidesHead" }) Check(a.Remove(k), "no " + k + " to take out");
    }

    static void OldSaveStillLoads() => WithStore(store =>
    {
        World w = Peace();
        string now = SaveCodec.Write(new GameSession { World = w });
        var map = (Dictionary<string, object>)Json.Parse(now);
        map["schema"] = 1.0; Bodiless(map);
        map.Remove("villagers");
        map.Remove("names");
        map.Remove("search");
        map.Remove("paths");
        map.Remove("origin");
        map.Remove("cultivation");
        map.Remove("bar"); map.Remove("wilds"); map.Remove("seclusion");
        ((Dictionary<string, object>)map["duelist"]).Remove("warned");
        string old = Json.Write(map);
        Check(!old.Contains("warned") && old.Contains("\"schema\": 1"), "not an old save");
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.WriteAllText(store.MainPath, old);
        World b = store.Load().Session.World;
        Check(b.Duelist == DuelistState.Peace && !b.DuelistWarned, "state");
        Equal(now, SaveCodec.Write(new GameSession { World = b }), "written again");
    });

    static void FailedWriteKeepsOld() => WithStore(store =>
    {
        store.Save(Finished());
        string before = File.ReadAllText(store.MainPath);
        using (new FileStream(store.TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            Throws<IOException>(() => store.Save(Finished()), "locked temp file");
        Equal(before, File.ReadAllText(store.MainPath), "old save changed");
    });

    static void UnknownPartKept() => WithStore(store =>
    {
        CosmeticCatalog cat = CosmeticCatalog.Parse(cosmeticJson, abilities);
        GameSession s = Finished();
        s.Appearance.OuterId = "outer.from_a_mod";
        store.Save(s);
        Equal("outer.from_a_mod", store.Load().Session.Appearance.OuterId, "id lost");
        Equal("outer.ferry_short", cat.ResolvePart("outer", "outer.from_a_mod"), "fallback");
    });

    // ---- screens around the fight ----

    static GameData Data() => new GameData { Combat = combatJson, Abilities = abilityJson, Cosmetics = cosmeticJson, Text = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")), Names = NameJson, Folk = File.ReadAllText(Path.Combine(dataDir, "folk.p1.json")), Items = File.ReadAllText(Path.Combine(dataDir, "items.p1.json")) };
    static GameFlow Flow(string save = null) => new GameFlow(Data(), save ?? Path.Combine(Path.GetTempPath(), "vandao-no-such-save", "slot.json"));
    static void Frames(GameFlow f, int n, double fps = 60) { for (int i = 0; i < n; i++) f.Update(1 / fps); }

    static void FlowGatesInput()
    {
        GameFlow f = Flow();
        Frames(f, 30);
        Equal(0L, f.World.TimeMs, "time ran on the help screen");
        f.Press(GameAction.SlotLeft);
        Equal(GameScreen.Play, f.Screen, "any key starts");
        Frames(f, 5);
        Equal(PlayerAction.None, f.World.Action, "the key that closed the help also slashed");
        f.Move = new Vec2(0, -1);
        f.AimPoint = new Vec2(4, 0);
        Vec2 from = f.World.PlayerPos;
        Frames(f, 30);
        Check(Math.Abs(from.Y - f.World.PlayerPos.Y - 2) < 0.06f, "half a second moved " + (from.Y - f.World.PlayerPos.Y));
        foreach (var (open, screen) in new[] { (GameAction.Back, GameScreen.Pause), (GameAction.Inventory, GameScreen.Bag) })
        {
            f.Press(open);
            Equal(screen, f.Screen, "opened");
            long time = f.World.TimeMs;
            f.Press(GameAction.SlotLeft);
            f.Press(GameAction.SlotSwift);
            Frames(f, 30);
            Equal(time, f.World.TimeMs, "time ran behind " + screen);
            f.Press(open);
            Frames(f, 3);
            Equal(PlayerAction.None, f.World.Action, "a command leaked out of " + screen);
        }
        f.FocusLost();
        Equal(GameScreen.Pause, f.Screen, "focus lost");
        Equal(Vec2.Zero, f.Move, "held keys after focus lost");
    }

    static PlayerInput WalkInAndStand(World w) => Aim(w, Command.None, w.Duelist == DuelistState.Idle ? new Vec2(1, 0) : Vec2.Zero);

    static void FlowRetry()
    {
        GameFlow f = Flow();
        f.Press(GameAction.Back);
        f.Press(GameAction.SwapOutfit);
        string outfit = f.Session.Appearance.OuterId;
        var log = new List<GameEvent>();
        f.AfterTick += () => log.AddRange(f.World.Events);
        f.Autopilot = WalkInAndStand;
        string first = null;
        for (int round = 0; round < 4; round++)
        {
            for (int i = 0; i < 3600 && f.World.PlayerAlive; i++) Frames(f, 1);
            Check(!f.World.PlayerAlive, "never died");
            first = first ?? Log(log);
            Equal(first, Log(log), "round " + round);
            log.Clear();
            f.Press(GameAction.Retry);
            Check(f.World.PlayerAlive && f.World.TimeMs == 0 && f.World.DuelistHp == 80 && f.World.Wounds.Count == 0, "retry kept something");
            Equal(outfit, f.Session.Appearance.OuterId, "outfit after retry");
        }
        World same = f.World;
        f.Press(GameAction.Retry);
        Check(ReferenceEquals(same, f.World), "retry in the middle of a fight");
    }

    static void FlowDeferredSave() => WithStore(store =>
    {
        GameFlow f = Flow(store.MainPath);
        f.Press(GameAction.Back);
        f.Autopilot = w => w.Wounds.Count == 0 ? WalkInAndStand(w) : Hunt(w);
        for (int i = 0; i < 3600 && f.World.Wounds.Count == 0; i++) Frames(f, 1);
        f.Press(GameAction.Save);
        Check(!File.Exists(store.MainPath), "saved during the fight");
        for (int i = 0; i < 3600 && !(f.World.IsSafePoint && !f.World.DuelistAlive); i++) Frames(f, 1);
        Frames(f, 2);
        Check(File.Exists(store.MainPath), "never saved after the fight");
        GameFlow g = Flow(store.MainPath);
        g.Press(GameAction.Load);
        Equal(GameScreen.Play, g.Screen, "screen after load");
        Check(!g.World.DuelistAlive && g.World.Wounds.Count == f.World.Wounds.Count && g.World.FerrymanMemories.Count == 1, "state after load");
    });

    static void FlowBannerFollowsFight()
    {
        GameFlow f = Flow();
        f.Press(GameAction.Back);
        void Until(Func<bool> stop, string what) { for (int i = 0; i < 3600; i++) { Frames(f, 1); if (stop()) return; } throw new CheckFailed(what); }
        f.Autopilot = w => new PlayerInput
        {
            AimPoint = tuning.Lamp,
            Move = w.Action == PlayerAction.TendLamp || Vec2.Distance(w.PlayerPos, tuning.Lamp) < 1.2f ? Vec2.Zero : tuning.Lamp - w.PlayerPos,
            Press = w.Duelist == DuelistState.Peace ? Command.None : w.CanTendLamp ? Command.Tend : w.LampLit ? Command.Skill : Command.None
        };
        Until(() => f.World.Duelist == DuelistState.Peace, "no peace");
        Equal(null, f.EndBanner, "banner before the moment has landed");
        Frames(f, 120);
        Equal(f.T("ui.end.peace"), f.EndBanner, "banner after two seconds of peace");
        f.Autopilot = Hunt;
        Until(() => f.World.DuelistBetrayed, "no betrayal");
        for (int i = 0; i < 600 && f.World.DuelistAlive && f.World.PlayerAlive; i++) { Equal(null, f.EndBanner, "victory banner during a fight"); Frames(f, 1); }
        Check(!f.World.DuelistAlive, "he should have lost this one");
        Frames(f, 120);
        Equal(f.T("ui.end.won"), f.EndBanner, "banner after the real victory");
    }

    static void FlowFrameRate()
    {
        string first = null;
        foreach (double fps in new[] { 30, 60, 144, 13.7 })
        {
            GameFlow f = Flow();
            f.Press(GameAction.Back);
            var log = new List<GameEvent>();
            f.AfterTick += () => { if (f.World.TimeMs <= 12000) log.AddRange(f.World.Events); };
            f.Autopilot = x => x.Duelist == DuelistState.Idle ? WalkInAndStand(x) : Scripted(x);
            Frames(f, (int)(12.5 * fps), fps);
            first = first ?? Log(log);
            Check(log.Count > 10, "nothing happened");
            Equal(first, Log(log), fps + " fps");
        }
    }

    static void TextComplete()
    {
        GameFlow f = Flow();
        var needed = new List<string> { f.Skill.NameKey };
        needed.AddRange(f.Catalog.Parts.Select(p => p.NameKey));
        needed.AddRange(f.Catalog.Skins.Select(s => s.Id));
        string root = Path.Combine(dataDir, "..", "..", "..") + Path.DirectorySeparatorChar;
        foreach (string file in Directory.GetFiles(Path.Combine(root, "Assets", "_VanDao"), "*.cs", SearchOption.AllDirectories))
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), "\"((ui|talk|bark|npc|role)\\.[a-z_.0-9]+[a-z0-9])\""))
                if (!m.Groups[1].Value.StartsWith("npc.")) needed.Add(m.Groups[1].Value);
        foreach (string who in new[] { "luc_nghi" }.Concat(f.World.Villagers.Select(v => v.Def.Trade)))
            foreach (string s in TalkLines.Kinds.Append("waiting")) needed.Add("talk." + who + "." + s);
        foreach (string trade in f.World.Villagers.Select(v => v.Def.Trade)) needed.AddRange(new[] { "role." + trade, "talk." + trade + ".name", "talk." + trade + ".no_name" });
        needed.AddRange(Words().Regions.Select(r => r.NameKey));
        foreach (string s in new[] { "sword_away", "cooldown", "no_qi" }) needed.Add("ui.refused." + s);
        string missing = string.Join(", ", needed.Distinct().Where(k => !f.HasText(k)));
        Check(needed.Count > 30, "found only " + needed.Count + " keys");
        Equal("", missing, "missing text");
    }

    static void RandomFights()
    {
        int wins = 0, deaths = 0;
        for (int seed = 0; seed < 200; seed++)
        {
            var rng = new Random(seed);
            World w = New();
            int hits = 0, taken = 0, died = 0;
            Vec2 move = Vec2.Zero;
            for (int i = 0; i < 6000; i++)
            {
                if (i % 25 == 0) move = new Vec2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1) + (w.DuelistPos - w.PlayerPos) * 0.15f;
                w.Tick(Aim(w, rng.Next(20) == 0 ? (Command)rng.Next(1, 5) : Command.None, move));
                foreach (GameEvent e in w.Events)
                {
                    if (e.Kind == EventKind.DuelistHit) hits += e.Amount;
                    if (e.Kind == EventKind.PlayerHit) taken += e.Amount;
                    if (e.Kind == EventKind.PlayerDied || e.Kind == EventKind.DuelistDied) died++;
                }
                Check(w.PlayerPos.IsFinite && w.DuelistPos.IsFinite, "position is not finite, seed " + seed);
                Check(w.QiMilli >= 0 && w.QiMilli <= 60000, "qi " + w.QiMilli + ", seed " + seed);
                foreach (Column c in tuning.Columns)
                {
                    Check(Vec2.Distance(c.Position, w.PlayerPos) >= c.Radius + tuning.PlayerRadius - 0.01f, "player inside a column, seed " + seed);
                    Check(Vec2.Distance(c.Position, w.DuelistPos) >= c.Radius + tuning.DuelistRadius - 0.01f, "duelist inside a column, seed " + seed);
                }
            }
            Equal(Math.Max(0, 100 - taken), w.PlayerHp, "player hp, seed " + seed);
            Equal(Math.Max(0, 80 - hits), w.DuelistHp, "duelist hp, seed " + seed);
            Check(died <= 1 && w.FerrymanMemories.Count(m => m.Kind == "saw_kill" || m.Kind == "heard_fight") <= 1, "double death or memory, seed " + seed);
            if (!w.DuelistAlive) wins++;
            if (!w.PlayerAlive) deaths++;
        }
        Check(wins > 0 && deaths > 0, "wins " + wins + ", deaths " + deaths);
        Console.WriteLine("      (bấm bừa: thắng " + wins + ", chết " + deaths + ")");
    }
}
