// SPDX-License-Identifier: GPL-3.0-or-later
using Android.App;
using Android.Content;
using Android.Graphics;
using Path = System.IO.Path;
using Resource = Meltype.Android.Resource;
using Android.OS;
using Android.Provider;
using Settings = Android.Provider.Settings;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using Meltype.AndroidCore;
using Meltype.Composition;
using Meltype.Config;
using System.Text;

namespace Meltype.Mobile;

[Activity(Name = "jp.gabriel2656.raytap.MainActivity", Label = "Raytap", MainLauncher = true, Exported = true)]
public sealed class MainActivity : Activity
{
    private TextView? _setupStatus;
    private Action? _refreshPreferences;
    private ISharedPreferences? _layoutPreferences;
    private ISharedPreferencesOnSharedPreferenceChangeListener? _layoutListener;
    private TextView? _dictionaryStatus;
    private string DictionaryPath => Path.Combine(FilesDir!.AbsolutePath, "user-dictionary.json");
    private int Dp(float value) => MobileStyle.Dp(this, value);
    protected override void AttachBaseContext(Context? context) =>
        base.AttachBaseContext(MobileStyle.ActivityContext(context!));
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        MobileStyle.Apply(this);
        Window!.SetSoftInputMode(SoftInput.AdjustResize);
        if (OperatingSystem.IsAndroidVersionAtLeast(30) && !OperatingSystem.IsAndroidVersionAtLeast(35)) Window.SetDecorFitsSystemWindows(false);
        var layout = new LinearLayout(this) { Orientation = Orientation.Vertical };
        layout.SetPadding(Dp(20), Dp(16), Dp(20), Dp(20));
        layout.SetBackgroundColor(MobileStyle.PageBackground);
        var header = new LinearLayout(this); header.SetGravity(GravityFlags.CenterVertical);
        var mark = new ImageView(this); mark.SetImageResource(Resource.Drawable.ic_meltype_mark);
        mark.ContentDescription = "Raytapのアイコン";
        header.AddView(mark, new LinearLayout.LayoutParams(Dp(28), Dp(28)) { RightMargin = Dp(8) });
        header.AddView(Label("Raytap · Android", 22, MobileStyle.Ink)); layout.AddView(header);
        _setupStatus = Label("設定を確認しています…", 13, MobileStyle.Muted);
        _setupStatus.SetPadding(0, Dp(12), 0, Dp(12)); layout.AddView(_setupStatus);
        Button Add(string text, Action action, LinearLayout? parent = null)
        {
            var button = new Button(this) { Text = text, TextSize = 14 };
            MobileStyle.Button(button);
            button.Click += (_, _) => action();
            (parent ?? layout).AddView(button, parent == null
                ? new LinearLayout.LayoutParams(-1, Dp(48)) { TopMargin = Dp(8) }
                : new LinearLayout.LayoutParams(0, Dp(48), 1) { LeftMargin = Dp(2), RightMargin = Dp(2) });
            return button;
        }
        var setup = new LinearLayout(this) { BaselineAligned = false }; layout.AddView(setup);
        Add("有効にする", () => StartActivity(new Intent(Settings.ActionInputMethodSettings)), setup);
        Add("キーボードを選ぶ", () => ((InputMethodManager)GetSystemService(InputMethodService)!).ShowInputMethodPicker(), setup);
        var layoutPreferences = GetSharedPreferences("keyboard-layout", FileCreationMode.Private)!;
        _layoutPreferences = layoutPreferences;
        var layoutRow = new LinearLayout(this); layoutRow.SetGravity(GravityFlags.CenterVertical);
        layoutRow.AddView(Label("キーボード配列", 14, MobileStyle.Ink), new LinearLayout.LayoutParams(0,-2,1));
        var layoutChoice = new Spinner(this) { ContentDescription = "キーボード配列" };
        var layoutAdapter = new ArrayAdapter<string>(this,global::Android.Resource.Layout.SimpleSpinnerItem,new[]{"QWERTY","GODAN","かなフリック"});
        layoutAdapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
        layoutChoice.Adapter = layoutAdapter;
        var selectedLayout = Math.Clamp(layoutPreferences.GetInt("layout-mode",2),0,2);
        layoutChoice.SetSelection(selectedLayout);
        layoutChoice.ItemSelected += (_,e) =>
        {
            if(e.Position==selectedLayout)return;
            if(layoutPreferences.Edit()!.PutInt("layout-mode",e.Position)!.Commit())
            { selectedLayout=e.Position; Recreate(); }
            else Toast.MakeText(this,"配列を保存できません。",ToastLength.Short)!.Show();
        };
        layoutRow.AddView(layoutChoice,new LinearLayout.LayoutParams(-2,Dp(48)));layout.AddView(layoutRow);
        var englishRow = new LinearLayout(this); englishRow.SetGravity(GravityFlags.CenterVertical);
        englishRow.AddView(Label("英字入力（カナ12）", 14, MobileStyle.Ink), new LinearLayout.LayoutParams(0,-2,1));
        var englishChoice = new Spinner(this) { ContentDescription = "英字入力" };
        var englishAdapter = new ArrayAdapter<string>(this,global::Android.Resource.Layout.SimpleSpinnerItem,new[]{"フリック","QWERTY"});
        englishAdapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
        englishChoice.Adapter = englishAdapter;
        var selectedEnglish = layoutPreferences.GetBoolean("kana12-english-qwerty", false) ? 1 : 0;
        englishChoice.SetSelection(selectedEnglish);
        englishChoice.ItemSelected += (_,e) =>
        {
            if(e.Position==selectedEnglish)return;
            if(layoutPreferences.Edit()!.PutBoolean("kana12-english-qwerty",e.Position==1)!.Commit()) selectedEnglish=e.Position;
            else Toast.MakeText(this,"英字入力の設定を保存できません。",ToastLength.Short)!.Show();
        };
        englishRow.AddView(englishChoice,new LinearLayout.LayoutParams(-2,Dp(48)));layout.AddView(englishRow);
        var numbersRow = new LinearLayout(this); numbersRow.SetGravity(GravityFlags.CenterVertical);
        numbersRow.AddView(Label("英語の数字入力（カナ12）", 14, MobileStyle.Ink), new LinearLayout.LayoutParams(0,-2,1));
        var numbersChoice = new Spinner(this) { ContentDescription = "英語の数字入力" };
        var numbersAdapter = new ArrayAdapter<string>(this,global::Android.Resource.Layout.SimpleSpinnerItem,new[]{"テンキー","QWERTY記号面"});
        numbersAdapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
        numbersChoice.Adapter = numbersAdapter;
        var selectedNumbers = layoutPreferences.GetBoolean("kana12-english-tenkey", true) ? 0 : 1;
        numbersChoice.SetSelection(selectedNumbers);
        numbersChoice.ItemSelected += (_,e) =>
        {
            if(e.Position==selectedNumbers)return;
            if(layoutPreferences.Edit()!.PutBoolean("kana12-english-tenkey",e.Position==0)!.Commit()) selectedNumbers=e.Position;
            else Toast.MakeText(this,"英語の数字入力の設定を保存できません。",ToastLength.Short)!.Show();
        };
        numbersRow.AddView(numbersChoice,new LinearLayout.LayoutParams(-2,Dp(48)));layout.AddView(numbersRow);
        var popupRow = new LinearLayout(this); popupRow.SetGravity(GravityFlags.CenterVertical);
        var popupSwitch = new Switch(this) { Text = "キー拡大ポップアップ（Raytap）", TextSize = 14, ContentDescription = "キー拡大ポップアップ" };
        popupSwitch.SetTextColor(MobileStyle.Ink);
        popupSwitch.Checked = layoutPreferences.GetBoolean("raytap-key-popup", true);
        popupSwitch.CheckedChange += (_,e) => layoutPreferences.Edit()!.PutBoolean("raytap-key-popup", e.IsChecked)!.Apply();
        popupRow.AddView(popupSwitch, new LinearLayout.LayoutParams(0,-2,1));
        var popupSizes = new[]{56,72,88};
        var popupSize = new Spinner(this) { ContentDescription = "キー拡大ポップアップの大きさ" };
        var popupSizeAdapter = new ArrayAdapter<string>(this,global::Android.Resource.Layout.SimpleSpinnerItem,new[]{"小","中","大"});
        popupSizeAdapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
        popupSize.Adapter = popupSizeAdapter;
        var selectedPopupSize = Array.IndexOf(popupSizes, layoutPreferences.GetInt("raytap-key-popup-size",72));
        popupSize.SetSelection(selectedPopupSize < 0 ? 1 : selectedPopupSize);
        popupSize.ItemSelected += (_,e) => layoutPreferences.Edit()!.PutInt("raytap-key-popup-size", popupSizes[e.Position])!.Apply();
        popupRow.AddView(popupSize,new LinearLayout.LayoutParams(-2,Dp(48)));layout.AddView(popupRow);
        var feedbackRow = new LinearLayout(this); feedbackRow.SetGravity(GravityFlags.CenterVertical);
        var soundSwitch = new Switch(this) { Text = "タップ音", TextSize = 14, ContentDescription = "タップ音" };
        soundSwitch.SetTextColor(MobileStyle.Ink);
        soundSwitch.Checked = layoutPreferences.GetBoolean("raytap-tap-sound", true);
        soundSwitch.CheckedChange += (_,e) => layoutPreferences.Edit()!.PutBoolean("raytap-tap-sound", e.IsChecked)!.Apply();
        feedbackRow.AddView(soundSwitch, new LinearLayout.LayoutParams(0,-2,1));
        var vibrationSwitch = new Switch(this) { Text = "タップ振動", TextSize = 14, ContentDescription = "タップ振動" };
        vibrationSwitch.SetTextColor(MobileStyle.Ink);
        vibrationSwitch.Checked = layoutPreferences.GetBoolean("raytap-tap-vibration", true);
        vibrationSwitch.CheckedChange += (_,e) => layoutPreferences.Edit()!.PutBoolean("raytap-tap-vibration", e.IsChecked)!.Apply();
        feedbackRow.AddView(vibrationSwitch, new LinearLayout.LayoutParams(0,-2,1));
        layout.AddView(feedbackRow);
        var backgroundRow = new LinearLayout(this); backgroundRow.SetGravity(GravityFlags.CenterVertical);
        var backgroundButton = new Button(this) { Text = "背景画像を選ぶ", TextSize = 14, ContentDescription = "背景画像を選ぶ" };
        MobileStyle.Button(backgroundButton);
        backgroundButton.Click += (_,_) =>
        {
            var intent = new Intent(Intent.ActionOpenDocument);
            intent.SetType("image/*");
            intent.AddCategory(Intent.CategoryOpenable);
            StartActivityForResult(intent, 4101);
        };
        backgroundRow.AddView(backgroundButton, new LinearLayout.LayoutParams(0,Dp(48),1));
        var backgroundClear = new Button(this) { Text = "背景なし", TextSize = 14, ContentDescription = "背景画像を消す" };
        MobileStyle.Button(backgroundClear);
        backgroundClear.Click += (_,_) =>
        {
            layoutPreferences.Edit()!.PutBoolean("raytap-background", false)!.Apply();
            Toast.MakeText(this, "背景を消しました。", ToastLength.Short)!.Show();
        };
        backgroundRow.AddView(backgroundClear, new LinearLayout.LayoutParams(0,Dp(48),1));
        var dimValues = new[]{0,30,50,70};
        var dimChoice = new Spinner(this) { ContentDescription = "背景の暗さ" };
        var dimAdapter = new ArrayAdapter<string>(this,global::Android.Resource.Layout.SimpleSpinnerItem,new[]{"暗さ0","暗さ弱","暗さ中","暗さ強"});
        dimAdapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
        dimChoice.Adapter = dimAdapter;
        var selectedDim = Array.IndexOf(dimValues, layoutPreferences.GetInt("raytap-background-dim",50));
        dimChoice.SetSelection(selectedDim < 0 ? 2 : selectedDim);
        dimChoice.ItemSelected += (_,e) => layoutPreferences.Edit()!.PutInt("raytap-background-dim", dimValues[e.Position])!.Apply();
        backgroundRow.AddView(dimChoice,new LinearLayout.LayoutParams(-2,Dp(48)));
        layout.AddView(backgroundRow);
        void BackgroundSlider(string title, string key, int min, int max, int fallback)
        {
            var row = new LinearLayout(this); row.SetGravity(GravityFlags.CenterVertical);
            row.AddView(Label(title, 13, MobileStyle.Ink), new LinearLayout.LayoutParams(Dp(72),-2));
            var slider = new SeekBar(this) { Max = max - min, ContentDescription = title };
            slider.Progress = Math.Clamp(layoutPreferences.GetInt(key, fallback), min, max) - min;
            slider.ProgressChanged += (_,e) =>
            {
                if (e.FromUser) layoutPreferences.Edit()!.PutInt(key, e.Progress + min)!.Apply();
            };
            row.AddView(slider, new LinearLayout.LayoutParams(0,Dp(48),1));
            layout.AddView(row);
        }
        BackgroundSlider("背景の拡大", "raytap-background-scale", 30, 600, 100);
        BackgroundSlider("背景の横位置", "raytap-background-offset-x", -150, 150, 0);
        BackgroundSlider("背景の縦位置", "raytap-background-offset-y", -150, 150, 0);
        var backgroundPreview = new RaytapBackgroundPreview(this, layoutPreferences);
        layout.AddView(backgroundPreview, new LinearLayout.LayoutParams(-1, Dp(220)) { TopMargin = Dp(8) });
        layout.AddView(Label("プレビューを指でドラッグして位置、ピンチで拡大縮小", 12, MobileStyle.Muted));
        Add("単語登録・辞書の取り込み", ShowDictionary);
        var themeRow = new LinearLayout(this);
        themeRow.SetGravity(GravityFlags.CenterVertical);
        themeRow.AddView(Label("テーマ", 14, MobileStyle.Ink), new LinearLayout.LayoutParams(0, -2, 1));
        var theme = new Spinner(this) { ContentDescription = "テーマ" };
        var themeAdapter = new ArrayAdapter<string>(this, global::Android.Resource.Layout.SimpleSpinnerItem,
            new[] { "システムに合わせる", "ライト", "ダーク" });
        themeAdapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
        theme.Adapter = themeAdapter;
        var selectedTheme = MobileStyle.Theme(this);
        theme.SetSelection(Enum.IsDefined(selectedTheme) ? (int)selectedTheme : 0);
        theme.ItemSelected += (_, e) =>
        {
            var chosen = (KeyboardTheme)e.Position;
            if (chosen == MobileStyle.Theme(this)) return;
            if (MobileStyle.SaveTheme(this, chosen)) Recreate();
            else Toast.MakeText(this, "テーマを保存できません。", ToastLength.Long)!.Show();
        };
        themeRow.AddView(theme, new LinearLayout.LayoutParams(-2, Dp(48)));
        layout.AddView(themeRow);
        _dictionaryStatus = Label("", 12, MobileStyle.Muted);
        _dictionaryStatus.SetPadding(0, Dp(4), 0, Dp(12)); layout.AddView(_dictionaryStatus); RefreshDictionary();
        var preferences = new InputPreferenceStore(Path.Combine(FilesDir!.AbsolutePath, "input-preferences.json"));
        var punctuation = new LinearLayout(this) { BaselineAligned = false };
        layout.AddView(punctuation);
        Spinner Choice(string title, string[] values)
        {
            var field = new LinearLayout(this) { Orientation = Orientation.Vertical };
            field.AddView(Label(title, 13, MobileStyle.Ink));
            var spinner = new Spinner(this);
            var adapter = new ArrayAdapter<string>(this, global::Android.Resource.Layout.SimpleSpinnerItem, values);
            adapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
            spinner.Adapter = adapter;
            field.AddView(spinner, new LinearLayout.LayoutParams(-1, Dp(48)));
            punctuation.AddView(field, new LinearLayout.LayoutParams(0, -2, 1)); return spinner;
        }
        var commas = new[] { "、", "，", "," }; var periods = new[] { "。", "．", "." };
        var comma = Choice("読点", ["、（読点）", "，（全角）", ",（半角）"]);
        var period = Choice("句点", ["。（句点）", "．（全角）", ".（半角）"]);
        Add("句読点を保存", () =>
        {
            try
            {
                preferences.Save(preferences.Current with { Comma = commas[comma.SelectedItemPosition], Period = periods[period.SelectedItemPosition] });
                Toast.MakeText(this, "句読点を保存しました。次の入力から反映します。", ToastLength.Short)!.Show();
            }
            catch (IOException) { SaveError(); }
        });
        void SaveError() => Toast.MakeText(this, "設定を保存できません。空き容量を確認してください。", ToastLength.Long)!.Show();
        var learning = new Switch(this) { Text = "変換の学習", TextSize = 14 };
        learning.SetTextColor(MobileStyle.Ink);
        learning.Enabled = selectedLayout == 0;
        layout.AddView(learning, new LinearLayout.LayoutParams(-1, Dp(56)) { TopMargin = Dp(8) });
        var learningStatus = Label("既存の辞書・履歴は保持します。", 12, MobileStyle.Muted); layout.AddView(learningStatus);
        var featureSwitches = new List<(Switch Control, InputFeatureSetting Feature)>();
        var refreshing = false;
        void RefreshPreferences()
        {
            refreshing = true;
            try
            {
                var settings = preferences.Current;
                selectedLayout = Math.Clamp(layoutPreferences.GetInt("layout-mode", 2), 0, 2);
                if (layoutChoice.SelectedItemPosition != selectedLayout) layoutChoice.SetSelection(selectedLayout);
                selectedEnglish = layoutPreferences.GetBoolean("kana12-english-qwerty", false) ? 1 : 0;
                if (englishChoice.SelectedItemPosition != selectedEnglish) englishChoice.SetSelection(selectedEnglish);
                selectedNumbers = layoutPreferences.GetBoolean("kana12-english-tenkey", true) ? 0 : 1;
                if (numbersChoice.SelectedItemPosition != selectedNumbers) numbersChoice.SetSelection(selectedNumbers);
                learning.Enabled = selectedLayout == 0;
                comma.SetSelection(Array.IndexOf(commas, settings.Comma));
                period.SetSelection(Array.IndexOf(periods, settings.Period));
                learning.Checked = selectedLayout == 0 && settings.LearningEnabled;
                foreach (var (control, feature) in featureSwitches)
                {
                    if (feature.Key == "ContextualLearning") control.Enabled = selectedLayout == 0;
                    control.Checked = (selectedLayout == 0 || feature.Key != "ContextualLearning") && feature.Read(settings);
                }
            }
            finally { refreshing = false; }
        }
        learning.CheckedChange += (_, e) =>
        {
            if (refreshing) return;
            try
            {
                preferences.Save(preferences.Current with { LearningEnabled = e.IsChecked });
            }
            catch (IOException) { SaveError(); }
            RefreshPreferences();
        };
        _refreshPreferences = RefreshPreferences;
        _layoutListener = new LayoutPreferenceListener(() => RunOnUiThread(RefreshPreferences));
        layoutPreferences.RegisterOnSharedPreferenceChangeListener(_layoutListener);
        layout.AddView(Label("入力設定", 18, MobileStyle.Ink));
        layout.AddView(Label("変更後はキーボードを開き直してください。自動・カナキーの上フリックで文字種、123キーの長押しで追加記号を選べます。予測候補は長押しで学習から削除します。", 12, MobileStyle.Muted));
        string? section = null;
        foreach (var feature in InputFeatureSettings.All.Where(f => f.Key != "EnterCommitsAsShown"))
        {
            if (section != feature.Section)
            {
                section = feature.Section;
                var heading = Label(section, 15, MobileStyle.Ink); heading.SetPadding(0, Dp(16), 0, Dp(4)); layout.AddView(heading);
            }
            var control = new Switch(this) { Text = feature.Title, TextSize = 14, ContentDescription = "設定 " + feature.Key };
            control.SetTextColor(MobileStyle.Ink);
            featureSwitches.Add((control, feature));
                if (feature.Key == "ContextualLearning") control.Enabled = selectedLayout == 0;
            layout.AddView(control, new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(6), BottomMargin = Dp(6) });
            control.CheckedChange += (_,e) =>
            {
                if (refreshing) return;
                try { preferences.Save(feature.Write(preferences.Current, e.IsChecked)); }
                catch (IOException) { SaveError(); }
            };
        }
        RefreshPreferences();
        var trial = Label("試し書き", 16, MobileStyle.Ink); trial.SetPadding(0, Dp(24), 0, Dp(8)); layout.AddView(trial);
        var editor = new EditText(this) { Id = Resource.Id.test_editor, Hint = "kyouhagoogledekensaku", TextSize = 17, InputType = InputTypes.ClassText | InputTypes.TextFlagMultiLine, Gravity = GravityFlags.Top };
        editor.SetTextColor(MobileStyle.Ink); editor.SetHintTextColor(MobileStyle.Muted);
        editor.Background = MobileStyle.Outline(this);
        editor.SetPadding(Dp(16), Dp(16), Dp(16), Dp(16));
        layout.AddView(editor, new LinearLayout.LayoutParams(-1, Dp(120)));
        var tip = Label("空白キーで変換 · 確定キーで確定", 12, MobileStyle.Muted);
        tip.SetPadding(0, Dp(10), 0, Dp(6)); layout.AddView(tip);
        Add("ライセンス", () =>
        {
            var text = ReadAsset("LICENSE.txt") + "\n\n" + ReadAsset("THIRD_PARTY_NOTICES.txt");
            var scroll = new ScrollView(this); scroll.AddView(new TextView(this) { Text = text, TextSize = 12 });
            using var dialog = new AlertDialog.Builder(this);
            dialog.SetTitle("Meltype / Mozc / 同梱ライブラリ");
            dialog.SetView(scroll);
            dialog.SetPositiveButton("閉じる", (_, _) => { });
            dialog.Show();
        });
        var version = PackageManager?.GetPackageInfo(PackageName!, (global::Android.Content.PM.PackageInfoFlags)0)?.VersionName;
        var about = Label($"Android {version}\nRaytapは、AoneSenbongi氏のMeltype Android（雪代／Yukishiro氏のMeltypeが基）を基にした個人用Forkです。変換にはOSS版Mozcと端末内AIのzenzを使用し、入力は端末内で処理します。", 12, MobileStyle.Muted);
        about.SetPadding(0, Dp(18), 0, 0); layout.AddView(about);
        var page = new ScrollView(this) { FillViewport = true }; page.AddView(layout);
        var frame = new FrameLayout(this); frame.AddView(page, new FrameLayout.LayoutParams(-1, -1));
        void ScrollEditor() { if (editor.HasFocus) page.Post(() => page.SmoothScrollTo(0, Math.Max(0, editor.Top - Dp(16)))); }
        editor.FocusChange += (_, e) => { if (e.HasFocus) page.PostDelayed(ScrollEditor, 200); };
        frame.SetOnApplyWindowInsetsListener(new SetupInsets(Dp(12), ScrollEditor));
        SetContentView(frame); frame.RequestApplyInsets();
        if (Intent?.GetBooleanExtra("semanticselftest", false) == true) ZenzDeviceSelfTest.StartSemantic(this);
        if (Intent?.GetBooleanExtra("zenzselftest", false) == true) ZenzDeviceSelfTest.Start(this);
        if (Intent?.GetBooleanExtra("zenzfastselftest", false) == true) FastZenzSelfTest.Start(this);
        else if (Intent?.GetBooleanExtra("selftest", false) == true) RunSelfTest(editor);
    }
    internal sealed class SetupInsets(int gap, Action scroll) : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View? view, WindowInsets? insets)
        {
            if (view == null || insets == null) throw new ArgumentNullException();
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout())!;
                var keyboard = insets.GetInsets(WindowInsets.Type.Ime())!;
                view.SetPadding(bars.Left, bars.Top + gap, bars.Right, Math.Max(bars.Bottom, keyboard.Bottom) + gap);
            }
            else view.SetPadding(insets.SystemWindowInsetLeft, insets.SystemWindowInsetTop + gap, insets.SystemWindowInsetRight, insets.SystemWindowInsetBottom + gap);
            view.Post(scroll); return insets;
        }
    }
    private void RefreshDictionary()
    {
        try { if (_dictionaryStatus != null) _dictionaryStatus.Text = $"ユーザー辞書 · {new AndroidUserDictionary(DictionaryPath).Count}件"; }
        catch (Exception ex) when (ex is IOException or DecoderFallbackException) { if (_dictionaryStatus != null) _dictionaryStatus.Text = "辞書を読めません。取り込み元を確認してください。"; }
    }
    private void ShowDictionary()
    {
        var fields = new LinearLayout(this) { Orientation = Orientation.Vertical }; fields.SetPadding(Dp(20), Dp(12), Dp(20), Dp(12));
        var reading = new EditText(this) { Hint = "読み（かな・英数字）", InputType = InputTypes.ClassText, ImeOptions = (ImeAction)0x1000000 };
        var word = new EditText(this) { Hint = "登録する単語・定型文", InputType = InputTypes.ClassText | InputTypes.TextFlagMultiLine, ImeOptions = (ImeAction)0x1000000 };
        reading.SetSingleLine(true); fields.AddView(reading); fields.AddView(word, new LinearLayout.LayoutParams(-1, Dp(96)));
        fields.AddView(Label("1文字の読みは候補のみ。既存の単語は保持します。", 12, MobileStyle.Muted));
        var register = new Button(this) { Text = "単語を登録" }; MobileStyle.Button(register); fields.AddView(register);
        var cancelEdit = new Button(this) { Text = "編集を取消" }; MobileStyle.Button(cancelEdit); cancelEdit.Visibility = ViewStates.Gone; fields.AddView(cancelEdit);
        var heading = Label("登録済みの単語", 14, MobileStyle.Ink); heading.SetPadding(0, Dp(16), 0, Dp(4)); fields.AddView(heading);
        var list = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var scroll = new ScrollView(this); scroll.AddView(list);
        fields.AddView(scroll, new LinearLayout.LayoutParams(-1, Dp(280)));
        UserWord? editing = null;
        void RefreshList()
        {
            list.RemoveAllViews();
            var words = new AndroidUserDictionary(DictionaryPath).Words;
            if (words.Count == 0)
            {
                list.AddView(Label("登録された単語はありません。", 13, MobileStyle.Muted));
                return;
            }
            foreach (var entry in words.Reverse())
            {
                var row = new LinearLayout(this) { Orientation = Orientation.Horizontal }; row.SetGravity(GravityFlags.CenterVertical);
                var text = new TextView(this) { Text = $"{entry.Reading} → {entry.Word}", TextSize = 15 };
                text.SetTextColor(MobileStyle.Ink);
                row.AddView(text, new LinearLayout.LayoutParams(0, -2, 1));
                var editButton = new Button(this) { Text = "編集" }; MobileStyle.Button(editButton);
                editButton.Click += (_, _) =>
                {
                    editing = entry; reading.Text = entry.Reading; word.Text = entry.Word;
                    register.Text = "変更を保存"; cancelEdit.Visibility = ViewStates.Visible;
                };
                row.AddView(editButton, new LinearLayout.LayoutParams(-2, Dp(44)));
                var deleteButton = new Button(this) { Text = "削除" }; MobileStyle.Button(deleteButton);
                deleteButton.Click += (_, _) =>
                {
                    var confirm = new AlertDialog.Builder(this);
                    confirm.SetTitle("単語を削除");
                    confirm.SetMessage($"「{entry.Word}」（読み：{entry.Reading}）を削除しますか？");
                    confirm.SetPositiveButton("削除", (_, _) =>
                    {
                        try
                        {
                            new AndroidUserDictionary(DictionaryPath).Remove(entry);
                            if (editing == entry) { editing = null; reading.Text = ""; word.Text = ""; register.Text = "単語を登録"; cancelEdit.Visibility = ViewStates.Gone; }
                            RefreshDictionary(); RefreshList();
                            Toast.MakeText(this, "削除しました。", ToastLength.Short)!.Show();
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Toast.MakeText(this, "辞書を保存できません。空き容量を確認してください。", ToastLength.Long)!.Show(); }
                    });
                    confirm.SetNegativeButton("取消", (_, _) => { });
                    confirm.Show();
                };
                row.AddView(deleteButton, new LinearLayout.LayoutParams(-2, Dp(44)));
                list.AddView(row);
            }
        }
        cancelEdit.Click += (_, _) =>
        {
            editing = null; reading.Text = ""; word.Text = "";
            register.Text = "単語を登録"; cancelEdit.Visibility = ViewStates.Gone;
        };
        register.Click += (_, _) =>
        {
            try
            {
                var dictionary = new AndroidUserDictionary(DictionaryPath);
                if (editing is { } before)
                {
                    var updated = dictionary.Update(before, reading.Text ?? "", word.Text ?? "");
                    editing = null; register.Text = "単語を登録"; cancelEdit.Visibility = ViewStates.Gone;
                    reading.Text = ""; word.Text = "";
                    RefreshDictionary(); RefreshList();
                    Toast.MakeText(this, updated ? "変更しました。次の入力から反映します。" : "対象の単語が見つかりませんでした。", ToastLength.Short)!.Show();
                }
                else
                {
                    var added = dictionary.Add(reading.Text ?? "", word.Text ?? "");
                    RefreshDictionary(); RefreshList();
                    Toast.MakeText(this, added == 0 ? "同じ単語は登録済みです。" : "登録しました。次の入力から反映します。", ToastLength.Short)!.Show();
                    reading.Text = ""; word.Text = "";
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Toast.MakeText(this, ex is InvalidDataException ? ex.Message : "辞書を保存できません。空き容量を確認してください。", ToastLength.Long)!.Show(); }
        };
        RefreshList();
        using var dialog = new AlertDialog.Builder(this);
        dialog.SetTitle("ユーザー辞書"); dialog.SetView(fields);
        dialog.SetNeutralButton("ファイルを取り込む", (_, _) =>
        {
            var intent = new Intent(Intent.ActionOpenDocument); intent.SetType("*/*"); intent.AddCategory(Intent.CategoryOpenable);
            StartActivityForResult(intent, 501);
        });
        dialog.SetPositiveButton("閉じる", (_, _) => { }); dialog.Show();
    }
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (resultCode != Result.Ok || data?.Data == null) return;
        if (requestCode == 4101) { SaveRaytapBackground(data); return; }
        if (requestCode != 501) return;
        try
        {
            using var input = ContentResolver!.OpenInputStream(data.Data)!;
            using var buffer = new MemoryStream(); var chunk = new byte[8192]; int count;
            while ((count = input.Read(chunk, 0, chunk.Length)) > 0) { buffer.Write(chunk, 0, count); if (buffer.Length > 1_000_000) throw new InvalidDataException("辞書ファイルは1MBまでです。"); }
            var result = new AndroidUserDictionary(DictionaryPath).Import(buffer.ToArray()); RefreshDictionary();
            Toast.MakeText(this, $"{result.Added}件登録しました。取り込めない項目は{result.Skipped}件です。", ToastLength.Long)!.Show();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        { Toast.MakeText(this, ex is InvalidDataException ? ex.Message : "辞書を読めません。UTF-8／UTF-16の辞書を選んでください。", ToastLength.Long)!.Show(); }
    }
    private TextView Label(string text, int size, Color color)
    {
        var label = new TextView(this) { Text = text, TextSize = size }; label.SetTextColor(color); return label;
    }
    private void SaveRaytapBackground(Intent data)
    {
        try
        {
            using var input = ContentResolver!.OpenInputStream(data.Data!)!;
            var path = Path.Combine(FilesDir!.AbsolutePath, "raytap-background.img");
            using (var output = File.Create(path)) input.CopyTo(output);
            GetSharedPreferences("keyboard-layout", FileCreationMode.Private)!.Edit()!
                .PutBoolean("raytap-background", true)!
                .PutLong("raytap-background-stamp", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())!
                .Apply();
            Toast.MakeText(this, "背景を設定しました。キーボードを開き直してください。", ToastLength.Long)!.Show();
        }
        catch (Exception)
        {
            Toast.MakeText(this, "背景画像を読み込めませんでした。", ToastLength.Long)!.Show();
        }
    }
    protected override void OnDestroy()
    {
        if (_layoutListener != null) _layoutPreferences?.UnregisterOnSharedPreferenceChangeListener(_layoutListener);
        _layoutListener?.Dispose(); _layoutListener = null;
        base.OnDestroy();
    }
    private sealed class LayoutPreferenceListener(Action changed) : Java.Lang.Object, ISharedPreferencesOnSharedPreferenceChangeListener
    {
        public void OnSharedPreferenceChanged(ISharedPreferences? preferences, string? key)
        { if (key is "layout-mode" or "kana12-english-qwerty" or "kana12-english-tenkey") changed(); }
    }
    protected override void OnResume()
    {
        base.OnResume();
        _refreshPreferences?.Invoke();
        var manager = (InputMethodManager)GetSystemService(InputMethodService)!;
        var enabled = manager.EnabledInputMethodList?.Any(method => method.PackageName == PackageName) == true;
        var selected = Settings.Secure.GetString(ContentResolver, Settings.Secure.DefaultInputMethod)?.StartsWith(PackageName + "/", StringComparison.Ordinal) == true;
        if (_setupStatus != null) _setupStatus.Text = selected ? "有効 · Raytapを選択中" : enabled ? "有効 · キーボード未選択" : "キーボード未設定";
    }
    private string ReadAsset(string name)
    {
        using var reader = new StreamReader(Assets!.Open(name)); return reader.ReadToEnd();
    }
    private void RunSelfTest(EditText editor)
    {
        var path = Path.Combine(FilesDir!.AbsolutePath, "selftest.txt");
        Task.Run(() =>
        {
            try
            {
                var converter = MozcJniBridge.Create(this, learning: false);
                if (!converter.Candidates("ごじ").Contains("誤字")) throw new Exception("Whole-reading homophone candidate missing: 誤字");
                var preview = "";
                var session = new AndroidInputSession(converter, converter.Candidates, (operation, text, _) => { if (operation == 0) preview = text; });
                foreach (var c in "kyouhagoogledekensaku") session.Character(c);
                if (!preview.Contains("google") || !preview.Contains("検索")) throw new Exception("Mixed live conversion failed: " + preview);
                foreach (var c in ",.?")
                {
                    session.Character(c);
                    if (!preview.Contains("検索")) throw new Exception("Punctuation removed conversion");
                }
                var output = preview;
                RunOnUiThread(() =>
                {
                    try
                    {
                        var connection = editor.OnCreateInputConnection(new EditorInfo())!;
                        connection.SetComposingText(output, 1);
                        if (editor.Text != output) throw new Exception("Editor composition failed");
                        connection.CommitText(output, 1);
                        if (editor.Text != output) throw new Exception("Editor commit duplicated composition");
                        File.WriteAllText(path, "PASS: JNI dictionary, goji homophones, mixed live conversion, punctuation, Android editor composition and commit\n" + output);
                    }
                    catch (Exception ex) { File.WriteAllText(path, "FAIL: " + ex); }
                });
            }
            catch (Exception ex) { File.WriteAllText(path, "FAIL: " + ex); }
        });
    }
}

// Raytap: drag/pinch preview for keyboard background position and scale.
internal sealed class RaytapBackgroundPreview : View
{
    private readonly ISharedPreferences _preferences;
    private readonly ScaleGestureDetector _pinch;
    private Bitmap? _bitmap;
    private long _stamp;
    private float _lastX, _lastY;
    private bool _dragging;

    public RaytapBackgroundPreview(Context context, ISharedPreferences preferences) : base(context)
    {
        _preferences = preferences;
        ContentDescription = "背景プレビュー。ドラッグで位置、ピンチで拡大縮小";
        _pinch = new ScaleGestureDetector(context, new PinchListener(this));
    }

    private sealed class PinchListener(RaytapBackgroundPreview owner)
        : ScaleGestureDetector.SimpleOnScaleGestureListener
    {
        public override bool OnScale(ScaleGestureDetector detector)
        {
            var scale = Math.Clamp(
                (int)Math.Round(owner._preferences.GetInt("raytap-background-scale", 100) * detector.ScaleFactor),
                30, 600);
            owner._preferences.Edit()!.PutInt("raytap-background-scale", scale)!.Apply();
            owner.Invalidate();
            return true;
        }
    }

    private void LoadBitmap()
    {
        var stamp = _preferences.GetLong("raytap-background-stamp", 0);
        if (_bitmap != null && stamp == _stamp) return;
        _stamp = stamp;
        try
        {
            var path = Path.Combine(Context!.FilesDir!.AbsolutePath, "raytap-background.img");
            if (!File.Exists(path)) { _bitmap = null; return; }
            var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
            BitmapFactory.DecodeFile(path, bounds);
            var sample = 1;
            while (bounds.OutWidth / sample > 1200 || bounds.OutHeight / sample > 1200) sample *= 2;
            _bitmap = BitmapFactory.DecodeFile(path,
                new BitmapFactory.Options { InSampleSize = sample });
        }
        catch (Exception) { _bitmap = null; }
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        LoadBitmap();
        canvas.DrawColor(MobileStyle.KeyboardBackground);
        if (_bitmap == null || Width <= 0 || Height <= 0) return;
        var drawable = new RaytapBackgroundDrawable(_bitmap,
            _preferences.GetInt("raytap-background-dim", 50),
            _preferences.GetInt("raytap-background-scale", 100),
            _preferences.GetInt("raytap-background-offset-x", 0),
            _preferences.GetInt("raytap-background-offset-y", 0));
        drawable.SetBounds(0, 0, Width, Height);
        drawable.Draw(canvas);
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e == null) return false;
        _pinch.OnTouchEvent(e);
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                _dragging = true;
                _lastX = e.GetX(); _lastY = e.GetY();
                Parent?.RequestDisallowInterceptTouchEvent(true);
                return true;
            case MotionEventActions.Move:
                if (_dragging && e.PointerCount == 1 && Width > 0 && Height > 0)
                {
                    var dx = (int)Math.Round((e.GetX() - _lastX) / Width * 100);
                    var dy = (int)Math.Round((e.GetY() - _lastY) / Height * 100);
                    if (dx != 0 || dy != 0)
                    {
                        var x = Math.Clamp(_preferences.GetInt("raytap-background-offset-x", 0) + dx, -150, 150);
                        var y = Math.Clamp(_preferences.GetInt("raytap-background-offset-y", 0) + dy, -150, 150);
                        _preferences.Edit()!
                            .PutInt("raytap-background-offset-x", x)!
                            .PutInt("raytap-background-offset-y", y)!
                            .Apply();
                        _lastX = e.GetX(); _lastY = e.GetY();
                        Invalidate();
                    }
                }
                return true;
            case MotionEventActions.Up:
            case MotionEventActions.Cancel:
                _dragging = false;
                Parent?.RequestDisallowInterceptTouchEvent(false);
                return true;
            default:
                return true;
        }
    }
}
