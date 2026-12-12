
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.Web.WebView2.Core;
using System;
using System.Threading.Tasks;

namespace YouTube_WinUI
{
    public sealed partial class MainWindow : Window
    {
        private bool _isLoggedIn;
        private bool _startupCompleted;
        private bool _isCheckingLogin;
        private bool _webViewInitialized;
        private bool _isShowingSettings;

        // 動画フルスクリーン
        private bool _isVideoFullscreen;
        private bool _wasMaximizedBeforeFullscreen;

        public MainWindow()
        {
            InitializeComponent();

            // NavigationViewを基本的に閉じた状態にする
            RootNavigationView.IsPaneOpen = false;

            // =====================================================
            // TitleBar
            // =====================================================

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            // =====================================================
            // Mica
            // =====================================================

            SystemBackdrop =
                new Microsoft.UI.Xaml.Media.MicaBackdrop();

            // =====================================================
            // WebView2 events
            // =====================================================

            YouTubeWebView.NavigationStarting +=
                YouTubeWebView_NavigationStarting;

            YouTubeWebView.NavigationCompleted +=
                YouTubeWebView_NavigationCompleted;

            // =====================================================
            // WebView2 initialization
            // =====================================================

            InitializeWebViewAsync();
        }

        // =========================================================
        // NavigationView Loaded
        // =========================================================

        private void RootNavigationView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            RootNavigationView.IsPaneOpen = false;
        }

        // =========================================================
        // ログイン確認画面
        // =========================================================


private void SkipLoginButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            SetLoginState(false);
            ShowYouTube();
        }

        private void SkipButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            SetLoginState(false);
            ShowYouTube();
        }

        private void LoginButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenGoogleLogin();
        }

        private void LoginHeaderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenGoogleLogin();
        }

        private void OpenGoogleLogin()
        {
            if (!_webViewInitialized ||
                YouTubeWebView.CoreWebView2 == null)
            {
                return;
            }

            if (LoadingRing != null)
            {
                LoadingRing.IsActive = true;
            }

            YouTubeWebView.CoreWebView2.Navigate(
                "https://accounts.google.com/ServiceLogin?service=youtube"
            );

            StartupOverlay.Visibility =
                Visibility.Collapsed;

            RootNavigationView.Visibility =
                Visibility.Visible;

            YouTubeWebView.Visibility =
                Visibility.Visible;

            UpdateBackButton();
        }

        // =========================================================
        // テーマ
        // =========================================================

        public async Task ApplyAppThemeAsync(string theme)
        {
            ElementTheme elementTheme =
                theme switch
                {
                    "Light" => ElementTheme.Light,
                    "Dark" => ElementTheme.Dark,
                    _ => ElementTheme.Default
                };

            if (Content is FrameworkElement root)
            {
                root.RequestedTheme =
                    elementTheme;
            }

            if (YouTubeWebView?.CoreWebView2 != null)
            {
                YouTubeWebView.CoreWebView2.Profile
                    .PreferredColorScheme =
                    theme switch
                    {
                        "Light" =>
                            CoreWebView2PreferredColorScheme.Light,

                        "Dark" =>
                            CoreWebView2PreferredColorScheme.Dark,

                        _ =>
                            CoreWebView2PreferredColorScheme.Auto
                    };
            }

            await Task.CompletedTask;
        }

        // =========================================================
        // WebView2 初期化
        // =========================================================

        private async void InitializeWebViewAsync()
        {
            try
            {
                await AppSettingsService.LoadAsync();

                await ApplyAppThemeAsync(
                    AppSettingsService.Current.Theme);

                await YouTubeWebView
                    .EnsureCoreWebView2Async();

                if (YouTubeWebView.CoreWebView2 == null)
                    return;

                await ApplyAppThemeAsync(
                    AppSettingsService.Current.Theme);

                // =================================================
                // WebView2 フルスクリーン監視
                // =================================================

                YouTubeWebView.CoreWebView2
                    .ContainsFullScreenElementChanged +=
                    CoreWebView2_ContainsFullScreenElementChanged;

                // =================================================
                // YouTube上部・左側ナビをCSSで非表示
                // DOM自体は削除しない
                // =================================================

                await YouTubeWebView.CoreWebView2
                    .AddScriptToExecuteOnDocumentCreatedAsync(
                    """
                    (() => {
                        const STYLE_ID =
                            'pindome-youtube-chrome-style';

                        function hideYouTubeChrome() {
                            if (!document.documentElement) {
                                return;
                            }

                            let style =
                                document.getElementById(STYLE_ID);

                            if (!style) {
                                style =
                                    document.createElement('style');

                                style.id = STYLE_ID;

                                style.textContent = `
                                    #masthead-container {
                                        display: none !important;
                                    }

                                    tp-yt-app-drawer#guide {
                                        display: none !important;
                                    }

                                    ytd-mini-guide-renderer {
                                        display: none !important;
                                    }
                                `;

                                (
                                    document.head ||
                                    document.documentElement
                                ).appendChild(style);
                            }
                        }

                        hideYouTubeChrome();

                        const observer =
                            new MutationObserver(() => {
                                hideYouTubeChrome();
                            });

                        if (document.documentElement) {
                            observer.observe(
                                document.documentElement,
                                {
                                    childList: true,
                                    subtree: true
                                }
                            );
                        }
                    })();
                    """);

                _webViewInitialized = true;

                YouTubeWebView.CoreWebView2.Navigate(
                    "https://www.youtube.com/"
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"WebView2 initialization error: {ex}"
                );

                if (LoadingRing != null)
                {
                    LoadingRing.IsActive = false;
                }
            }
        }

        // =========================================================
        // WebView2 Navigation
        // =========================================================

        private void YouTubeWebView_NavigationStarting(
            WebView2 sender,
            CoreWebView2NavigationStartingEventArgs args)
        {
            PageLoadingBar.Visibility =
                Visibility.Visible;

            UpdateBackButton();
        }

        private async void YouTubeWebView_NavigationCompleted(
            WebView2 sender,
            CoreWebView2NavigationCompletedEventArgs args)
        {
            PageLoadingBar.Visibility =
                Visibility.Collapsed;

            UpdateBackButton();

            if (!args.IsSuccess)
            {
                if (!_startupCompleted &&
                    LoadingRing != null)
                {
                    LoadingRing.IsActive = false;
                }

                return;
            }

            string url =
                YouTubeWebView.Source?.ToString() ?? "";

            System.Diagnostics.Debug.WriteLine(
                $"NavigationCompleted: {url}"
            );

            // =====================================================
            // Googleログイン
            // =====================================================

            if (url.Contains(
                "accounts.google.com",
                StringComparison.OrdinalIgnoreCase))
            {
                StartupOverlay.Visibility =
                    Visibility.Collapsed;

                RootNavigationView.Visibility =
                    Visibility.Visible;

                YouTubeWebView.Visibility =
                    Visibility.Visible;

                UpdateBackButton();

                return;
            }

            // =====================================================
            // YouTube
            // =====================================================

            if (url.Contains(
                "youtube.com",
                StringComparison.OrdinalIgnoreCase))
            {
                if (!_startupCompleted)
                {
                    await CheckLoginStateAsync();
                }

                await HideYouTubeChromeAsync();

                UpdateBackButton();
            }
        }

        // =========================================================
        // YouTube Chrome 非表示
        // =========================================================

        private async Task HideYouTubeChromeAsync()
        {
            if (YouTubeWebView?.CoreWebView2 == null)
                return;

            try
            {
                await YouTubeWebView.CoreWebView2
                    .ExecuteScriptAsync(
                    """
                    (() => {
                        const STYLE_ID =
                            'pindome-youtube-chrome-style';

                        let style =
                            document.getElementById(STYLE_ID);

                        if (style) {
                            return;
                        }

                        style =
                            document.createElement('style');

                        style.id = STYLE_ID;

                        style.textContent = `
                            #masthead-container {
                                display: none !important;
                            }

                            tp-yt-app-drawer#guide {
                                display: none !important;
                            }

                            ytd-mini-guide-renderer {
                                display: none !important;
                            }
                        `;

                        (
                            document.head ||
                            document.documentElement
                        ).appendChild(style);
                    })();
                    """
                    );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"HideYouTube chrome error: {ex}"
                );
            }
        }

        // =========================================================
        // ログイン状態確認
        // =========================================================

        private async Task CheckLoginStateAsync()
        {
            if (_isCheckingLogin)
                return;

            if (_startupCompleted)
                return;

            if (YouTubeWebView?.CoreWebView2 == null)
                return;

            _isCheckingLogin = true;

            try
            {
                if (LoadingRing != null)
                {
                    LoadingRing.IsActive = true;
                }

                var cookieManager =
                    YouTubeWebView.CoreWebView2
                        .CookieManager;

                var cookies =
                    await cookieManager.GetCookiesAsync(
                        "https://www.youtube.com/"
                    );

                bool hasLoginCookie = false;

                foreach (var cookie in cookies)
                {
                    string name =
                        cookie.Name.ToLowerInvariant();

                    if (
                        name == "sid" ||
                        name == "ssid" ||
                        name == "hsid" ||
                        name == "lsid" ||
                        name == "__secure-1psid" ||
                        name == "__secure-3psid" ||
                        name == "__secure-1psidts" ||
                        name == "__secure-3psidts"
                    )
                    {
                        hasLoginCookie = true;
                        break;
                    }
                }

                if (hasLoginCookie)
                {
                    SetLoginState(true);
                    ShowYouTube();
                }
                else
                {
                    SetLoginState(false);
                    ShowLoginChoice();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Login check error: {ex}"
                );

                if (LoadingRing != null)
                {
                    LoadingRing.IsActive = false;
                }
            }
            finally
            {
                _isCheckingLogin = false;
            }
        }

        private void SetLoginState(bool loggedIn)
        {
            _isLoggedIn = loggedIn;

            if (loggedIn)
            {
                NotificationButton.Visibility =
                    Visibility.Visible;

                UserPicture.Visibility =
                    Visibility.Visible;

                LoginHeaderButton.Visibility =
                    Visibility.Collapsed;
            }
            else
            {
                NotificationButton.Visibility =
                    Visibility.Collapsed;

                UserPicture.Visibility =
                    Visibility.Collapsed;

                LoginHeaderButton.Visibility =
                    Visibility.Visible;
            }
        }

        // =========================================================
        // YouTube表示
        // =========================================================

        private void ShowYouTube()
        {
            _startupCompleted = true;
            _isShowingSettings = false;

            StartupOverlay.Visibility =
                Visibility.Collapsed;

            RootNavigationView.Visibility =
                Visibility.Visible;

            YouTubeWebView.Visibility =
                Visibility.Visible;

            ContentFrame.Visibility =
                Visibility.Collapsed;

            if (LoadingRing != null)
            {
                LoadingRing.IsActive = false;
            }

            // 起動時と同じナビゲーション状態
            RootNavigationView.PaneDisplayMode =
                NavigationViewPaneDisplayMode.LeftCompact;

            RootNavigationView.IsPaneOpen = false;

            UpdateBackButton();
        }

        private void ShowLoginChoice()
        {
            LoadingPanel.Visibility =
                Visibility.Collapsed;

            LoginChoicePanel.Visibility =
                Visibility.Visible;

            if (LoadingRing != null)
            {
                LoadingRing.IsActive = false;
            }
        }

        // =========================================================
        // 戻るボタン
        // =========================================================

        private void UpdateBackButton()
        {
            if (AppTitleBar == null)
                return;

            if (_isVideoFullscreen)
            {
                AppTitleBar.IsBackButtonEnabled = false;
                return;
            }

            if (_isShowingSettings)
            {
                AppTitleBar.IsBackButtonEnabled = true;
                return;
            }

            if (YouTubeWebView?.CoreWebView2 == null)
            {
                AppTitleBar.IsBackButtonEnabled = false;
                return;
            }

            AppTitleBar.IsBackButtonEnabled =
                YouTubeWebView.CoreWebView2.CanGoBack;
        }

        private async void AppTitleBar_BackRequested(
            TitleBar sender,
            object args)
        {
            // 動画フルスクリーン中
            if (_isVideoFullscreen)
            {
                try
                {
                    await YouTubeWebView
                        .CoreWebView2
                        .ExecuteScriptAsync(
                            "document.exitFullscreen();"
                        );
                }
                catch
                {
                }

                return;
            }

            // 設定画面
            if (_isShowingSettings)
            {
                HideSettings();
                return;
            }

            // WebView2履歴
            if (YouTubeWebView?.CoreWebView2 != null &&
                YouTubeWebView.CoreWebView2.CanGoBack)
            {
                YouTubeWebView.CoreWebView2.GoBack();
            }

            UpdateBackButton();
        }

        // =========================================================
        // NavigationView
        // =========================================================

        private void AppTitleBar_PaneToggleRequested(
            TitleBar sender,
            object args)
        {
            RootNavigationView.IsPaneOpen =
                !RootNavigationView.IsPaneOpen;
        }

        private void RootNavigationView_SelectionChanged(
            NavigationView sender,
            NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItem is not NavigationViewItem item)
                return;

            string? tag =
                item.Tag?.ToString();

            if (string.IsNullOrEmpty(tag))
                return;

            switch (tag)
            {
                case "home":
                    NavigateYouTubeSpa("/");
                    break;

                case "shorts":
                    NavigateYouTubeSpa("/shorts");
                    break;

                case "subscriptions":
                    NavigateYouTubeSpa(
                        "/feed/subscriptions");
                    break;

                case "channel":
                    OpenMyChannelAsync();
                    break;

                case "history":
                    NavigateYouTubeSpa(
                        "/feed/history");
                    break;

                case "playlists":
                    NavigateYouTubeSpa(
                        "/playlist?list=WL");
                    break;

                case "watch-later":
                    NavigateYouTubeSpa(
                        "/playlist?list=WL");
                    break;

                case "liked":
                    NavigateYouTubeSpa(
                        "/playlist?list=LL");
                    break;

                case "created":
                    NavigateYouTubeSpa(
                        "/feed/videos");
                    break;

                case "offline":
                    NavigateYouTubeSpa(
                        "/feed/downloads");
                    break;
            }

            // 起動時と同じ閉じた状態を維持
            RootNavigationView.IsPaneOpen = false;
        }

        // =========================================================
        // YouTube SPA Navigation
        // =========================================================

private async void NavigateYouTubeSpa(
    string path)
        {
            if (!_webViewInitialized ||
                YouTubeWebView?.CoreWebView2 == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                string url;

                if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    url = path;
                }
                else
                {
                    if (!path.StartsWith("/"))
                    {
                        path = "/" + path;
                    }

                    url = "https://www.youtube.com" + path;
                }

                System.Diagnostics.Debug.WriteLine(
                    $"YouTube navigation: {url}");

                YouTubeWebView.CoreWebView2.Navigate(url);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"YouTube navigation error: {ex}");
            }
        }
        // =========================================================
        // マイチャンネル
        // =========================================================

        private async void OpenMyChannelAsync()
        {
            if (YouTubeWebView?.CoreWebView2 == null)
                return;

            try
            {
                string script =
                    """
                    (() => {
                        const accountButton =
                            document.querySelector(
                                'ytd-topbar-menu-button-renderer button#avatar-btn'
                            );

                        if (!accountButton) {
                            return "account-not-found";
                        }

                        accountButton.click();

                        setTimeout(() => {
                            const menu =
                                document.querySelector(
                                    'ytd-popup-container'
                                );

                            if (!menu)
                                return;

                            const links =
                                Array.from(
                                    menu.querySelectorAll(
                                        'a[href]'
                                    )
                                );

                            const channel =
                                links.find(a => {
                                    const href =
                                        a.getAttribute('href');

                                    if (!href)
                                        return false;

                                    return (
                                        href.startsWith('/@') ||
                                        href.startsWith('/channel/')
                                    );
                                });

                            if (channel) {
                                channel.click();
                            }
                        }, 200);

                        return "clicked";
                    })();
                    """;

                string result =
                    await YouTubeWebView.CoreWebView2
                        .ExecuteScriptAsync(script);

                System.Diagnostics.Debug.WriteLine(
                    $"My channel: {result}"
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"My channel error: {ex}"
                );
            }
        }

        // =========================================================
        // 設定
        // =========================================================

        private void ShowSettings()
        {
            _isShowingSettings = true;

            YouTubeWebView.Visibility =
                Visibility.Collapsed;

            ContentFrame.Visibility =
                Visibility.Visible;

            ContentFrame.Navigate(
                typeof(SettingsPage)
            );

            if (ContentFrame.Content
                is SettingsPage settingsPage)
            {
                settingsPage.SetMainWindow(this);
            }

            UpdateBackButton();
        }

        private void HideSettingsVisualOnly()
        {
            if (!_isShowingSettings)
                return;

            _isShowingSettings = false;

            ContentFrame.Visibility =
                Visibility.Collapsed;

            YouTubeWebView.Visibility =
                Visibility.Visible;

            UpdateBackButton();
        }

        private void HideSettings()
        {
            if (!_isShowingSettings)
                return;

            _isShowingSettings = false;

            ContentFrame.Visibility =
                Visibility.Collapsed;

            YouTubeWebView.Visibility =
                Visibility.Visible;

            RootNavigationView.SelectedItem =
                HomeNavigationItem;

            UpdateBackButton();
        }

        // =========================================================
        // 検索
        // =========================================================

        private async void SearchBox_QuerySubmitted(
            AutoSuggestBox sender,
            AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            string query =
                SearchBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(query))
                return;

            if (!_webViewInitialized ||
                YouTubeWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string script =
                    $$"""
                    (() => {
                        const query =
                            {{System.Text.Json.JsonSerializer.Serialize(query)}};

                        const searchInput =
                            document.querySelector(
                                'ytd-searchbox input#search'
                            ) ||
                            document.querySelector(
                                'input#search'
                            );

                        if (!searchInput) {
                            return "search-box-not-found";
                        }

                        const setter =
                            Object.getOwnPropertyDescriptor(
                                HTMLInputElement.prototype,
                                'value'
                            ).set;

                        setter.call(
                            searchInput,
                            query
                        );

                        searchInput.dispatchEvent(
                            new Event(
                                'input',
                                {
                                    bubbles: true,
                                    composed: true
                                }
                            )
                        );

                        searchInput.dispatchEvent(
                            new Event(
                                'change',
                                {
                                    bubbles: true,
                                    composed: true
                                }
                            )
                        );

                        searchInput.dispatchEvent(
                            new KeyboardEvent(
                                'keydown',
                                {
                                    key: 'Enter',
                                    code: 'Enter',
                                    keyCode: 13,
                                    which: 13,
                                    bubbles: true,
                                    composed: true
                                }
                            )
                        );

                        searchInput.dispatchEvent(
                            new KeyboardEvent(
                                'keyup',
                                {
                                    key: 'Enter',
                                    code: 'Enter',
                                    keyCode: 13,
                                    which: 13,
                                    bubbles: true,
                                    composed: true
                                }
                            )
                        );

                        setTimeout(() => {
                            const button =
                                document.querySelector(
                                    '#search-icon-legacy'
                                );

                            if (button) {
                                button.click();
                            }
                        }, 50);

                        return "youtube-search";
                    })();
                    """;

                string result =
                    await YouTubeWebView.CoreWebView2
                        .ExecuteScriptAsync(script);

                System.Diagnostics.Debug.WriteLine(
                    $"YouTube search: {query} / {result}"
                );

                if (result.Contains(
                    "search-box-not-found",
                    StringComparison.OrdinalIgnoreCase))
                {
                    string encoded =
                        Uri.EscapeDataString(query);

                    NavigateYouTubeSpa(
                        $"/results?search_query={encoded}"
                    );
                }

                SearchBox.Text = "";

                await Task.Delay(300);

                UpdateBackButton();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"YouTube search error: {ex}"
                );
            }
        }

        // =========================================================
        // 通知
        // =========================================================

        private async void NotificationButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (YouTubeWebView?.CoreWebView2 == null)
                return;

            try
            {
                string script =
                    """
                    (() => {
                        const selectors = [
                            'ytd-notification-topbar-button-renderer button',
                            'ytd-notification-topbar-button-renderer yt-icon-button button',
                            'button[aria-label*="通知"]',
                            'button[aria-label*="Notifications"]'
                        ];

                        for (const selector of selectors) {
                            const button =
                                document.querySelector(selector);

                            if (button) {
                                button.click();
                                return true;
                            }
                        }

                        return false;
                    })();
                    """;

                string result =
                    await YouTubeWebView.CoreWebView2
                        .ExecuteScriptAsync(script);

                System.Diagnostics.Debug.WriteLine(
                    $"Notification click: {result}"
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Notification error: {ex}"
                );
            }
        }

        // =========================================================
        // ユーザーアイコン
        // =========================================================

        private async void UserPicture_Tapped(
            object sender,
            TappedRoutedEventArgs e)
        {
            if (YouTubeWebView?.CoreWebView2 == null)
                return;

            try
            {
                string script =
                    """
                    (() => {
                        const selectors = [
                            'ytd-topbar-menu-button-renderer button#avatar-btn',
                            'button#avatar-btn',
                            'button[aria-label*="アカウント"]',
                            'button[aria-label*="Account"]'
                        ];

                        for (const selector of selectors) {
                            const button =
                                document.querySelector(selector);

                            if (button) {
                                button.click();
                                return true;
                            }
                        }

                        return false;
                    })();
                    """;

                string result =
                    await YouTubeWebView.CoreWebView2
                        .ExecuteScriptAsync(script);

                System.Diagnostics.Debug.WriteLine(
                    $"User menu click: {result}"
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"User menu error: {ex}"
                );
            }
        }

        // =========================================================
        // WebView2 動画フルスクリーン検知
        // =========================================================

        private void CoreWebView2_ContainsFullScreenElementChanged(
            object? sender,
            object e)
        {
            if (YouTubeWebView?.CoreWebView2 == null)
                return;

            bool isFullscreen =
                YouTubeWebView.CoreWebView2
                    .ContainsFullScreenElement;

            if (isFullscreen == _isVideoFullscreen)
                return;

            if (isFullscreen)
            {
                EnterVideoFullscreen();
            }
            else
            {
                ExitVideoFullscreen();
            }
        }

        // =========================================================
        // 動画フルスクリーン開始
        // =========================================================

        private void EnterVideoFullscreen()
        {
            try
            {
                if (_isVideoFullscreen)
                    return;

                // フルスクリーン前の状態を保存
                if (AppWindow.Presenter
                    is OverlappedPresenter presenter)
                {
                    _wasMaximizedBeforeFullscreen =
                        presenter.State ==
                        OverlappedPresenterState.Maximized;
                }
                else
                {
                    _wasMaximizedBeforeFullscreen =
                        false;
                }

                _isVideoFullscreen = true;

                // =====================================================
                // タイトルバー・プログレスバーを消す
                // =====================================================

                TitleBarRow.Height =
                    new GridLength(0);

                LoadingBarRow.Height =
                    new GridLength(0);

                AppTitleBar.Visibility =
                    Visibility.Collapsed;

                // =====================================================
                // NavigationViewは消さない
                // WebView2がNavigationView.Contentにあるため
                // =====================================================

                RootNavigationView.PaneDisplayMode =
                    NavigationViewPaneDisplayMode.LeftMinimal;

                RootNavigationView.IsPaneOpen =
                    false;

                // =====================================================
                // 設定画面は閉じる
                // =====================================================

                ContentFrame.Visibility =
                    Visibility.Collapsed;

                // =====================================================
                // WebView2
                // =====================================================

                YouTubeWebView.Visibility =
                    Visibility.Visible;

                YouTubeWebView.HorizontalAlignment =
                    HorizontalAlignment.Stretch;

                YouTubeWebView.VerticalAlignment =
                    VerticalAlignment.Stretch;

                // =====================================================
                // ウィンドウをフルスクリーン
                // =====================================================

                AppWindow.SetPresenter(
                    AppWindowPresenterKind.FullScreen);

                RootNavigationView.UpdateLayout();
                YouTubeWebView.UpdateLayout();

                UpdateBackButton();

                System.Diagnostics.Debug.WriteLine(
                    "YouTube video fullscreen: ON"
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Enter fullscreen error: {ex}"
                );
            }
        }

        // =========================================================
        // 動画フルスクリーン終了
        // =========================================================

        private void ExitVideoFullscreen()
        {
            _isVideoFullscreen = false;

            // =====================================================
            // ウィンドウを通常表示へ戻す
            // =====================================================

            if (AppWindow.Presenter.Kind ==
                AppWindowPresenterKind.FullScreen)
            {
                AppWindow.SetPresenter(
                    AppWindowPresenterKind.Overlapped);
            }

            // =====================================================
            // フルスクリーン前が最大化だった場合は最大化へ戻す
            // =====================================================

            if (_wasMaximizedBeforeFullscreen &&
                AppWindow.Presenter
                    is OverlappedPresenter overlappedPresenter)
            {
                overlappedPresenter.Maximize();
            }

            // =====================================================
            // タイトルバー・プログレスバーを復元
            // =====================================================

            TitleBarRow.Height =
                new GridLength(48);

            LoadingBarRow.Height =
                new GridLength(3);

            AppTitleBar.Visibility =
                Visibility.Visible;

            // =====================================================
            // NavigationViewを起動時と同じ状態へ戻す
            // =====================================================

            RootNavigationView.Visibility =
                Visibility.Visible;

            RootNavigationView.PaneDisplayMode =
                NavigationViewPaneDisplayMode.LeftCompact;

            RootNavigationView.IsPaneOpen =
                false;

            // =====================================================
            // WebView2を表示
            // =====================================================

            YouTubeWebView.Visibility =
                Visibility.Visible;

            YouTubeWebView.HorizontalAlignment =
                HorizontalAlignment.Stretch;

            YouTubeWebView.VerticalAlignment =
                VerticalAlignment.Stretch;

            RootNavigationView.UpdateLayout();
            YouTubeWebView.UpdateLayout();

            UpdateBackButton();

            System.Diagnostics.Debug.WriteLine(
                "YouTube video fullscreen: OFF"
            );
        }
    }
}
