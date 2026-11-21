using System.Windows.Forms;

namespace OwOStreamDeck;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--test")
        {
            RunVerificationTests();
            return;
        }

        // Enable High DPI awareness and visual styles for modern Windows display
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Global safety exception handler
        Application.ThreadException += (sender, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"Unhandled ThreadException: {e.Exception.Message}");
            MessageBox.Show(
                $"Đã xảy ra lỗi: {e.Exception.Message}",
                "OwO Stream Deck - Cảnh báo",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        };

        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Unhandled Domain Exception: {ex.Message}");
            }
        };

        Application.Run(new MainForm());
    }

    private static void RunVerificationTests()
    {
        var service = Services.InventoryService.Instance;
        service.ClearInventory();

        // 1. Test Zoo Parsing (Scenario 1)
        string zooText = "<a:gem:123456789> <a:gcamel:987654321>⁰⁰¹ :question:⁰⁰⁰\r\n<:fabled:123456789> :unicorn:⁰⁰⁰";
        var res1 = service.ParseTextAndSync(zooText);
        Console.WriteLine($"[TEST 1] Zoo Sync Success={res1.Success}, PetsFound={res1.PetsFound}, Message={res1.Message}");

        var pets = service.GetPets();
        Console.WriteLine($"[TEST 1] Pets count in dropdown: {pets.Count}");
        foreach (var p in pets)
        {
            Console.WriteLine($"[TEST 1] - Pet: {p.Name}, Count: {p.Count}, Rarity: {p.Rarity}, Rank: {p.RarityRank}, Display: {p.DisplayText}");
        }

        // Verify gcamel is first (rank 8), unicorn is present (count 0), question is NOT present
        if (pets.Count != 2 || pets[0].Name != "gcamel" || pets[1].Name != "unicorn" || pets.Any(p => p.Name == "question"))
        {
            Console.WriteLine("[TEST 1 FAILED] Zoo validation failed!");
            Environment.Exit(1);
        }

        // 2. Test Team Parsing (Scenario 2: Multi-line realistic OwO format)
        string realTeamText = "🛡️ <@769557228189253683>'s Team\r\n[1]  snowman\r\nLvl 18 (49%) • HP 1200 • DMG 350 • DEF 150 • Weapon 39%G59KWX    54.2%\r\n[2]  tiger2\r\nLvl 45 (12%) • HP 2000 • DMG 500 • DEF 250\r\n[3]  cow\r\nLvl 30 (90%) • HP 2500 • DMG 150 • DEF 300 • Weapon 80%G7UM0G    89.5%";
        var res2 = service.ParseTextAndSync(realTeamText);
        Console.WriteLine($"[TEST 2] Realistic Multi-line Team Sync Success={res2.Success}, PetsFound={res2.PetsFound}, Message={res2.Message}");

        var activeTeam = service.GetActiveTeam();
        Console.WriteLine($"[TEST 2 DEBUG] Slot 1: Pet='{activeTeam?.Slot1?.AnimalName}', Weapon='{activeTeam?.Slot1?.WeaponId}'");
        Console.WriteLine($"[TEST 2 DEBUG] Slot 2: Pet='{activeTeam?.Slot2?.AnimalName}', Weapon='{activeTeam?.Slot2?.WeaponId}'");
        Console.WriteLine($"[TEST 2 DEBUG] Slot 3: Pet='{activeTeam?.Slot3?.AnimalName}', Weapon='{activeTeam?.Slot3?.WeaponId}'");

        if (activeTeam == null || activeTeam.Slot1?.AnimalName != "snowman" || activeTeam.Slot1?.WeaponId != "G59KWX" || activeTeam.Slot2?.AnimalName != "tiger2" || activeTeam.Slot3?.AnimalName != "cow" || activeTeam.Slot3?.WeaponId != "G7UM0G")
        {
            Console.WriteLine("[TEST 2 FAILED] Realistic active team parsing failed!");
            Environment.Exit(2);
        }
        Console.WriteLine($"[TEST 2] Slot 1: {activeTeam.Slot1?.AnimalName}, Weapon: {activeTeam.Slot1?.WeaponId}");
        Console.WriteLine($"[TEST 2] Slot 2: {activeTeam.Slot2?.AnimalName}, Weapon: {activeTeam.Slot2?.WeaponId}");
        Console.WriteLine($"[TEST 2] Slot 3: {activeTeam.Slot3?.AnimalName}, Weapon: {activeTeam.Slot3?.WeaponId}");

        // 3. Test BuildClearTeamQueue (Scenario 4)
        var queue = Services.TeamService.BuildClearTeamQueue(new List<Models.TeamSlot>(), activeTeam);
        Console.WriteLine($"[TEST 3] Clear Team Queue count: {queue.Count}");
        foreach (var step in queue)
        {
            Console.WriteLine($"[TEST 3] - Step: {step.CommandText} ({step.Description})");
        }

        if (queue.Count != 3 || queue[0].CommandText != "owo team remove snowman" || queue[1].CommandText != "owo team remove tiger2" || queue[2].CommandText != "owo team remove cow")
        {
            Console.WriteLine("[TEST 3 FAILED] Clear team queue failed!");
            Environment.Exit(3);
        }

        // 4. Test ConfigService and Command Groups (Scenario 5)
        var config = Services.ConfigService.LoadConfig();
        var utilGroup = config.Groups.FirstOrDefault(g => g.Id == "utility");
        if (utilGroup != null)
        {
            foreach (var cmd in utilGroup.Commands)
            {
                if (!string.IsNullOrEmpty(cmd.PreCheckCommand))
                {
                    Console.WriteLine($"[TEST 4 FAILED] PreCheckCommand is not null for {cmd.Id}!");
                    Environment.Exit(4);
                }
            }
        }
        Console.WriteLine("[TEST 4] Utility PreCheckCommands verified as null.");

        var hbGroup = config.Groups.FirstOrDefault(g => g.Id == "huntbot");
        var mgGroup = config.Groups.FirstOrDefault(g => g.Id == "minigames");
        var gemsGroup = config.Groups.FirstOrDefault(g => g.Id == "gems_combo");
        if (hbGroup == null || hbGroup.Commands.Count < 6)
        {
            Console.WriteLine("[TEST 5 FAILED] Huntbot group missing or incomplete!");
            Environment.Exit(5);
        }
        if (mgGroup == null || mgGroup.Commands.Count != 7)
        {
            Console.WriteLine("[TEST 5 FAILED] Minigames group missing or incomplete!");
            Environment.Exit(6);
        }
        if (gemsGroup == null || gemsGroup.Commands.Count != 7)
        {
            Console.WriteLine("[TEST 5 FAILED] Gems Combo group missing or incomplete!");
            Environment.Exit(6);
        }
        Console.WriteLine($"[TEST 5] Huntbot ({hbGroup.Commands.Count} cmds), Minigames ({mgGroup.Commands.Count} cmds) & Gems Combo ({gemsGroup.Commands.Count} cmds) groups verified.");

        // 5. Test ClearActiveTeamSlot
        service.ClearActiveTeamSlot(1);
        var updatedTeam = service.GetActiveTeam();
        if (updatedTeam?.Slot1 != null)
        {
            Console.WriteLine("[TEST 6 FAILED] Slot 1 was not cleared!");
            Environment.Exit(7);
        }
        Console.WriteLine("[TEST 6] Slot 1 cleared successfully.");

        // 6. Test v1.2.0 Hotkey Labels
        var farmGroup = config.Groups.FirstOrDefault(g => g.Id == "farm");
        var comboCmd = farmGroup?.Commands.FirstOrDefault(c => c.Id == "combo_hb");
        var prayCmd = farmGroup?.Commands.FirstOrDefault(c => c.Id == "pray");

        if (comboCmd == null || !comboCmd.Label.Contains("[F1]"))
        {
            Console.WriteLine("[TEST 7 FAILED] combo_hb missing [F1] label!");
            Environment.Exit(8);
        }
        if (prayCmd == null || !prayCmd.Label.Contains("[F2]"))
        {
            Console.WriteLine("[TEST 7 FAILED] pray missing [F2] label!");
            Environment.Exit(9);
        }
        Console.WriteLine($"[TEST 7] Hotkey labels verified: {comboCmd.Label}, {prayCmd.Label}");

        // 7. Test CooldownCompleted event in CooldownManager
        var cooldownMgr = new Services.CooldownManager();
        string completedId = "";
        cooldownMgr.CooldownCompleted += (id) => completedId = id;

        var dummyBtn = new Button();
        var dummyCmd = new Models.CommandItem { Id = "test_cmd", Label = "Test", CooldownSeconds = 1 };
        cooldownMgr.RegisterButton(dummyBtn, dummyCmd);

        Task.Run(async () =>
        {
            await cooldownMgr.TriggerCommandAsync("test_cmd", token => Task.FromResult(true));
        }).GetAwaiter().GetResult();

        if (completedId != "test_cmd")
        {
            Console.WriteLine("[TEST 8 FAILED] CooldownCompleted event was not received!");
            Environment.Exit(10);
        }
        Console.WriteLine("[TEST 8] CooldownCompleted event verified successfully.");

        // 8. Test AudioService Procedural WAV and Custom File Check
        byte[] wav = Services.AudioService.GenerateProceduralPopWav(620, 90, 0.22);
        if (wav.Length < 44 ||
            wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F' ||
            wav[8] != 'W' || wav[9] != 'A' || wav[10] != 'V' || wav[11] != 'E')
        {
            Console.WriteLine("[TEST 9 FAILED] Procedural WAV header is invalid!");
            Environment.Exit(11);
        }
        Services.AudioService.Instance.PlayNotification();
        Console.WriteLine($"[TEST 9] Procedural soft pop WAV ({wav.Length} bytes) and AudioService playback verified.");

        Console.WriteLine("ALL TESTS PASSED SUCCESSFULLY!");
    }
}
