using GamePublishing.Models;
using GamePublishing.Models.Channels;
using GamePublishing.Services;

namespace GamePublishing.UI;

/// <summary>Năm tab quản lý: Game, Studio, Người chơi, Máy chủ và nhân vật, Kênh thanh toán.</summary>
public partial class MainForm
{
    private enum GameView { List, Contracts, Revenue }

    private GameView _gameView = GameView.List;

    private readonly ComboBox cboGameStatus = new() { Name = "cboGameStatus", DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox cboGameSort = new() { Name = "cboGameSort", DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly TextBox txtGameSearch = new() { Name = "txtGameSearch", Width = 180 };
    private readonly DataGridView gridGames = UiHelper.NewGrid("gridGames");

    private readonly TextBox txtStudioSearch = new() { Name = "txtStudioSearch", Width = 180 };
    private readonly DataGridView gridStudios = UiHelper.NewGrid("gridStudios");

    private readonly TextBox txtPlayerId = new() { Name = "txtPlayerId", Width = 90 };
    private readonly TextBox txtPlayerName = new() { Name = "txtPlayerName", Width = 160 };
    private readonly CheckBox chkPlayerLocked = new() { Name = "chkPlayerLocked", Text = "Chỉ tài khoản bị khóa", AutoSize = true, Margin = new Padding(12, 7, 3, 3) };
    private readonly ComboBox cboPlayerSort = new() { Name = "cboPlayerSort", DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly DataGridView gridPlayers = NewTopGrid("gridPlayers", 250);
    private readonly Label lblPlayerDetail = new() { Name = "lblPlayerDetail", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
    private readonly DataGridView gridPlayerDetail = UiHelper.NewGrid("gridPlayerDetail");

    private readonly ComboBox cboServerGame = new() { Name = "cboServerGame", DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
    private readonly DataGridView gridServers = NewTopGrid("gridServers", 230);
    private readonly Label lblServerDetail = new() { Name = "lblServerDetail", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
    private readonly DataGridView gridCharacters = UiHelper.NewGrid("gridCharacters");

    private readonly DataGridView gridChannels = NewTopGrid("gridChannels", 150);
    private readonly ComboBox cboTxChannel = new() { Name = "cboTxChannel", DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
    private readonly DataGridView gridTransactions = UiHelper.NewGrid("gridTransactions");

    // ---------------------------------------------------------------- Game

    private TabPage BuildGameTab()
    {
        UiHelper.FillEnum<GameStatus>(cboGameStatus, "Tất cả trạng thái");
        cboGameSort.Items.AddRange(new object[] { "Mã game", "Tên game", "Doanh thu giảm dần" });
        cboGameSort.SelectedIndex = 0;
        cboGameStatus.SelectedIndexChanged += (s, e) => ShowGameList();
        txtGameSearch.TextChanged += (s, e) => ShowGameList();
        cboGameSort.SelectedIndexChanged += (s, e) =>
        {
            switch (cboGameSort.SelectedIndex)
            {
                case 0: _publisher.Games.Sort(g => g.GameId); break;
                case 1: _publisher.Games.Sort(g => g.Title); break;
                default: _publisher.Games.Sort(g => g.Revenue, true); break;
            }
            ShowGameList();
        };

        var filters = NewBar(Caption("Trạng thái:"), cboGameStatus, Caption("Sắp theo:"), cboGameSort,
            Caption("Tìm theo tên:"), txtGameSearch);
        var buttons = NewBar(
            NewButton("btnGameAdd", "Thêm", () =>
            {
                if (ShowEntry(new GameForm(_publisher))) SetStatus("Đã thêm game.");
            }),
            NewButton("btnGameEdit", "Sửa", () =>
            {
                if (ShowEntry(new GameForm(_publisher, SelectedGame()))) SetStatus("Đã cập nhật game.");
            }),
            NewButton("btnGamePublish", "Phát hành", PublishGame),
            NewButton("btnGameClose", "Đóng game", () =>
            {
                Game game = SelectedGame();
                if (!UiHelper.Confirm($"Đóng game {game}? Game đã đóng không nhận nạp tiền nữa.")) return;
                game.CloseGame();
                SetStatus($"Đã đóng game {game.GameId}.");
            }),
            NewButton("btnGameShare", "Đổi tỷ lệ chia", ChangeShare),
            NewButton("btnGameDelete", "Xóa", () =>
            {
                Game game = SelectedGame();
                if (!UiHelper.Confirm($"Xóa game {game}?")) return;
                _publisher.RemoveGame(game.GameId);
                SetStatus($"Đã xóa game {game.GameId}.");
            }),
            NewButton("btnGameList", "Danh sách game", () => _gameView = GameView.List),
            NewButton("btnGameContracts", "Bảng hợp đồng", () => _gameView = GameView.Contracts),
            NewButton("btnGameRevenue", "Bảng doanh thu", () => _gameView = GameView.Revenue));
        return NewTab("tabGame", "Game", gridGames, filters, buttons);
    }

    private void ShowGameList()
    {
        _gameView = GameView.List;
        RefreshGames();
    }

    private void RefreshGames()
    {
        if (_gameView == GameView.Contracts)
        {
            UiHelper.Fill(gridGames, StatisticsReport.Contracts(_publisher));
            return;
        }
        if (_gameView == GameView.Revenue)
        {
            UiHelper.Fill(gridGames, StatisticsReport.RevenueByGame(_publisher));
            return;
        }

        IEnumerable<Game> games = _publisher.Games.GetAll();
        if (UiHelper.SelectedEnum<GameStatus>(cboGameStatus) is GameStatus status)
            games = _publisher.Games.Where(g => g.Status == status);
        string keyword = txtGameSearch.Text.Trim();
        if (keyword != "")
            games = games.Where(g => g.Title.Contains(keyword, StringComparison.CurrentCultureIgnoreCase));
        UiHelper.Fill(gridGames, Game.Headers, games);
    }

    /// <summary>Cả ba bảng của tab Game đều có mã game ở cột đầu.</summary>
    private Game SelectedGame() => _publisher.Games.Get(UiHelper.SelectedCell(gridGames));

    private void PublishGame()
    {
        Game game = SelectedGame();
        var form = new InputForm($"Phát hành {game}");
        TextBox txtLicense = form.AddText("Số giấy phép", "txtLicense");
        DateTimePicker dtpRelease = form.AddDate("Ngày phát hành", "dtpRelease", DateTime.Today);
        form.OnSave = () => game.Publish(txtLicense.Text, dtpRelease.Value);
        if (ShowEntry(form)) SetStatus($"Đã phát hành game {game.GameId}.");
    }

    private void ChangeShare()
    {
        Game game = SelectedGame();
        var form = new InputForm($"Đổi tỷ lệ chia của {game}");
        TextBox txtShare = form.AddText("Tỷ lệ chia mới (%)", "txtShare");
        form.OnSave = () => game.ChangeShare(UiHelper.ParsePercent(txtShare.Text, "Tỷ lệ chia"));
        if (ShowEntry(form)) SetStatus($"Đã đổi tỷ lệ chia của game {game.GameId}.");
    }

    // ---------------------------------------------------------------- Studio

    private TabPage BuildStudioTab()
    {
        txtStudioSearch.TextChanged += (s, e) => RefreshStudios();
        var filters = NewBar(Caption("Tìm theo tên:"), txtStudioSearch);
        var buttons = NewBar(
            NewButton("btnStudioAdd", "Thêm", () =>
            {
                if (ShowEntry(new StudioForm(_publisher))) SetStatus("Đã thêm studio.");
            }),
            NewButton("btnStudioEdit", "Sửa", () =>
            {
                if (ShowEntry(new StudioForm(_publisher, SelectedStudio()))) SetStatus("Đã cập nhật studio.");
            }),
            NewButton("btnStudioDelete", "Xóa", () =>
            {
                Studio studio = SelectedStudio();
                if (!UiHelper.Confirm($"Xóa studio {studio}?")) return;
                _publisher.RemoveStudio(studio.StudioId);
                SetStatus($"Đã xóa studio {studio.StudioId}.");
            }),
            NewButton("btnStudioGames", "Game của studio", () =>
            {
                Studio studio = SelectedStudio();
                List<Game> games = _publisher.Games.Where(g => g.Studio == studio);
                UiHelper.Info(games.Count == 0
                    ? $"{studio.Name} chưa có game nào."
                    : $"{studio.Name} có {games.Count} game:\n" + string.Join("\n", games));
            }, refresh: false));
        return NewTab("tabStudio", "Studio", gridStudios, filters, buttons);
    }

    private void RefreshStudios()
    {
        string keyword = txtStudioSearch.Text.Trim();
        UiHelper.Fill(gridStudios, Studio.Headers, keyword == ""
            ? _publisher.Studios.GetAll()
            : _publisher.Studios.Where(s => s.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)));
    }

    private Studio SelectedStudio() => _publisher.Studios.Get(UiHelper.SelectedCell(gridStudios));

    // ---------------------------------------------------------------- Người chơi

    private TabPage BuildPlayerTab()
    {
        cboPlayerSort.Items.AddRange(new object[] { "Mã", "Tên", "Tuổi" });
        cboPlayerSort.SelectedIndex = 0;
        txtPlayerName.TextChanged += (s, e) => RefreshPlayers();
        chkPlayerLocked.CheckedChanged += (s, e) => RefreshPlayers();
        cboPlayerSort.SelectedIndexChanged += (s, e) =>
        {
            switch (cboPlayerSort.SelectedIndex)
            {
                case 0: _publisher.Players.Sort(x => x.PlayerId); break;
                // Tên tiếng Việt sắp theo tên gọi (từ cuối cùng) trước, rồi mới tới họ và tên đệm.
                case 1: _publisher.Players.Sort(x => x.FullName.Split(' ').Last() + " " + x.FullName); break;
                default: _publisher.Players.Sort(x => x.Age); break;
            }
            RefreshPlayers();
        };
        gridPlayers.SelectionChanged += (s, e) => ShowPlayerCharacters();

        var filters = NewBar(
            Caption("Tìm theo mã:"), txtPlayerId,
            NewButton("btnPlayerFind", "Tìm", () =>
            {
                if (txtPlayerId.Text.Trim() == "") RefreshPlayers();
                else UiHelper.Fill(gridPlayers, Player.Headers, new[] { _publisher.Players.Get(txtPlayerId.Text) });
            }, refresh: false),
            Caption("Tìm theo tên:"), txtPlayerName, chkPlayerLocked, Caption("Sắp theo:"), cboPlayerSort);
        var buttons = NewBar(
            NewButton("btnPlayerAdd", "Thêm", () =>
            {
                if (ShowEntry(new PlayerForm(_publisher))) SetStatus("Đã thêm người chơi.");
            }),
            NewButton("btnPlayerEdit", "Sửa", () =>
            {
                if (ShowEntry(new PlayerForm(_publisher, SelectedPlayer()))) SetStatus("Đã cập nhật người chơi.");
            }),
            NewButton("btnPlayerLock", "Khóa / mở khóa", () =>
            {
                Player player = SelectedPlayer();
                if (player.IsLocked) player.Unlock();
                else player.Lock();
                SetStatus($"Tài khoản {player.PlayerId}: {(player.IsLocked ? "đã khóa" : "đã mở khóa")}.");
            }),
            NewButton("btnPlayerDelete", "Xóa", () =>
            {
                Player player = SelectedPlayer();
                if (!UiHelper.Confirm($"Xóa người chơi {player}?")) return;
                _publisher.RemovePlayer(player.PlayerId);
                SetStatus($"Đã xóa người chơi {player.PlayerId}.");
            }),
            NewButton("btnPlayerGifts", "Quà VIP", () =>
            {
                lblPlayerDetail.Text = "Danh sách nhận quà VIP (hạng Vàng trở lên, tài khoản không bị khóa)";
                UiHelper.Fill(gridPlayerDetail, PlayerSummary.Headers,
                    _publisher.SummarizeAll().Where(s => s.EligibleForGift));
            }, refresh: false));
        return NewTab("tabPlayer", "Người chơi", gridPlayerDetail, filters, buttons, gridPlayers, NewBar(lblPlayerDetail));
    }

    private void RefreshPlayers()
    {
        IEnumerable<Player> players = chkPlayerLocked.Checked
            ? _publisher.Players.Where(x => x.IsLocked)
            : _publisher.Players.GetAll();
        string keyword = txtPlayerName.Text.Trim();
        if (keyword != "")
            players = players.Where(x => x.FullName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase));
        UiHelper.Fill(gridPlayers, Player.Headers, players);
        ShowPlayerCharacters();
    }

    private void ShowPlayerCharacters()
    {
        Player? player = gridPlayers.CurrentRow == null
            ? null
            : _publisher.Players.Find(UiHelper.SelectedCell(gridPlayers));
        lblPlayerDetail.Text = player == null ? "Nhân vật của người chơi" : $"Nhân vật của {player}";
        UiHelper.Fill(gridPlayerDetail, Character.Headers,
            player == null ? new List<Character>() : _publisher.CharactersOf(player));
    }

    private Player SelectedPlayer() => _publisher.Players.Get(UiHelper.SelectedCell(gridPlayers));

    // ---------------------------------------------------------------- Máy chủ và nhân vật

    private TabPage BuildServerTab()
    {
        cboServerGame.SelectedIndexChanged += (s, e) =>
        {
            if (!_busy) RefreshServers();
        };
        gridServers.SelectionChanged += (s, e) => ShowServerCharacters();

        var filters = NewBar(Caption("Game:"), cboServerGame);
        var buttons = NewBar(
            NewButton("btnServerOpen", "Mở máy chủ", () =>
            {
                if (ShowEntry(new ServerForm(_publisher))) SetStatus("Đã mở máy chủ.");
            }),
            NewButton("btnServerEdit", "Sửa", () =>
            {
                if (ShowEntry(new ServerForm(_publisher, SelectedServer()))) SetStatus("Đã cập nhật máy chủ.");
            }),
            NewButton("btnServerMerge", "Gộp máy chủ", MergeServer),
            NewButton("btnServerDelete", "Xóa máy chủ", () =>
            {
                Server server = SelectedServer();
                if (!UiHelper.Confirm($"Xóa máy chủ {server}?")) return;
                _publisher.RemoveServer(server.ServerId);
                SetStatus($"Đã xóa máy chủ {server.ServerId}.");
            }),
            NewButton("btnCharacterAdd", "Tạo nhân vật", () =>
            {
                Server? server = gridServers.CurrentRow == null ? null : SelectedServer();
                if (ShowEntry(new CharacterForm(_publisher, server))) SetStatus("Đã tạo nhân vật.");
            }),
            NewButton("btnCharacterDelete", "Xóa nhân vật", () =>
            {
                string nickname = UiHelper.SelectedCell(gridCharacters, 0);
                string playerId = UiHelper.SelectedCell(gridCharacters, 1);
                string serverId = UiHelper.SelectedCell(gridCharacters, 3);
                if (!UiHelper.Confirm($"Xóa nhân vật {nickname} trên máy chủ {serverId}?")) return;
                _publisher.RemoveCharacter(serverId, playerId);
                SetStatus($"Đã xóa nhân vật {nickname}.");
            }));
        return NewTab("tabServer", "Máy chủ và nhân vật", gridCharacters, filters, buttons, gridServers, NewBar(lblServerDetail));
    }

    private void RefreshServers()
    {
        UiHelper.Fill(gridServers, Server.Headers, cboServerGame.SelectedItem is Game game
            ? _publisher.ServersOf(game)
            : _publisher.Servers);
        ShowServerCharacters();
    }

    private void ShowServerCharacters()
    {
        Server? server = gridServers.CurrentRow == null
            ? null
            : _publisher.Servers.FirstOrDefault(s => s.ServerId == UiHelper.SelectedCell(gridServers));
        lblServerDetail.Text = server == null ? "Nhân vật của máy chủ" : $"Nhân vật của máy chủ {server}";
        UiHelper.Fill(gridCharacters, Character.Headers,
            server == null ? new List<Character>() : server.Characters);
    }

    private Server SelectedServer() => _publisher.GetServer(UiHelper.SelectedCell(gridServers));

    private void MergeServer()
    {
        Server source = SelectedServer();
        var form = new InputForm($"Gộp máy chủ {source}");
        ComboBox cboTarget = form.AddCombo("Gộp vào máy chủ", "cboTarget");
        UiHelper.FillCombo(cboTarget, _publisher.ServersOf(source.Game).Where(s => s != source));
        form.OnSave = () => source.MergeInto(UiHelper.Selected<Server>(cboTarget, "máy chủ đích"));
        if (ShowEntry(form)) SetStatus($"Đã gộp {source.ServerId} vào {source.MergedInto?.ServerId}.");
    }

    // ---------------------------------------------------------------- Kênh thanh toán

    private TabPage BuildChannelTab()
    {
        cboTxChannel.SelectedIndexChanged += (s, e) =>
        {
            if (!_busy) RefreshChannels();
        };
        var bar = NewBar(Caption("Lịch sử giao dịch của:"), cboTxChannel, NewButton("btnTopUp", "Nạp tiền cho nhân vật", TopUp));
        return NewTab("tabChannel", "Kênh thanh toán", gridTransactions, gridChannels, bar);
    }

    private void RefreshChannels()
    {
        UiHelper.Fill(gridChannels, PaymentChannel.Headers, _publisher.Channels);
        UiHelper.Fill(gridTransactions, Transaction.Headers, cboTxChannel.SelectedItem is PaymentChannel channel
            ? channel.History
            : _publisher.AllTransactions());
    }

    private void TopUp()
    {
        using var form = new TopUpForm(_publisher, cboTxChannel.SelectedItem as PaymentChannel);
        if (form.ShowDialog(this) != DialogResult.OK || form.Result is not Transaction tx) return;
        RefreshAll();
        if (tx.Status == TransactionStatus.Success)
        {
            SetStatus($"Giao dịch {tx.TransactionId} thành công.");
            UiHelper.Info($"Giao dịch {tx.TransactionId} thành công: phí {tx.Fee:N0} đ, thực nhận {tx.Net:N0} đ.");
        }
        else
        {
            SetStatus($"Giao dịch {tx.TransactionId} bị từ chối.");
            UiHelper.Error($"Giao dịch {tx.TransactionId} bị từ chối: {tx.Note}");
        }
    }
}
