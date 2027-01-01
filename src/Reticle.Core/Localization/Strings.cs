namespace Reticle.Core.Localization;

public static class Strings
{
    private const string Fallback = "en";

    private static readonly string[] Codes = ["tr", "en", "ru"];

    public static IReadOnlyList<string> Languages => Codes;

    // Yeni dil: Codes'a kodu, her satıra çevirisini ekle.
    private static readonly Dictionary<Text, string[]> Table = new()
    {
        [Text.Editor] = ["Düzenleyici", "Editor", "Редактор"],
        [Text.Presets] = ["Kayıtlılar", "Presets", "Пресеты"],
        [Text.Settings] = ["Ayarlar", "Settings", "Настройки"],
        [Text.About] = ["Hakkında", "About", "О программе"],
        [Text.Minimize] = ["Simge durumuna küçült", "Minimize", "Свернуть"],
        [Text.Maximize] = ["Ekranı kapla", "Maximize", "Развернуть"],
        [Text.Restore] = ["Önceki boyuta dön", "Restore", "Восстановить"],
        [Text.Close] = ["Kapat", "Close", "Закрыть"],
        [Text.Crosshair] = ["Nişangâh", "Crosshair", "Прицел"],
        [Text.Preview] = ["Önizleme", "Preview", "Просмотр"],
        [Text.Background] = ["Arka plan", "Background", "Фон"],
        [Text.Lines] = ["Çizgiler", "Lines", "Линии"],
        [Text.Length] = ["Uzunluk", "Length", "Длина"],
        [Text.Thickness] = ["Kalınlık", "Thickness", "Толщина"],
        [Text.Gap] = ["Boşluk", "Gap", "Отступ"],
        [Text.Rotation] = ["Döndürme", "Rotation", "Поворот"],
        [Text.TStyle] = ["T stili (üst çizgi yok)", "T-style (no top line)", "T-стиль (без верхней линии)"],
        [Text.Center] = ["Merkez", "Center", "Центр"],
        [Text.Size] = ["Boyut", "Size", "Размер"],
        [Text.CenterFilled] = ["İçi dolu", "Filled", "С заливкой"],
        [Text.ShapeSquare] = ["Kare", "Square", "Квадрат"],
        [Text.ShapeCircle] = ["Daire", "Circle", "Круг"],
        [Text.ShapeDiamond] = ["Elmas", "Diamond", "Ромб"],
        [Text.ShapeStar] = ["Yıldız", "Star", "Звезда"],
        [Text.ShapeHeart] = ["Kalp", "Heart", "Сердце"],
        [Text.ShapeRoof] = ["Çatı", "Roof", "Крыша"],
        [Text.ShapeTriangle] = ["Üçgen", "Triangle", "Треугольник"],
        [Text.ShapeHexagon] = ["Altıgen", "Hexagon", "Шестиугольник"],
        [Text.Ring] = ["Halka", "Ring", "Кольцо"],
        [Text.Radius] = ["Yarıçap", "Radius", "Радиус"],
        [Text.Segments] = ["Parça", "Segments", "Сегменты"],
        [Text.RingGap] = ["Aralık", "Spacing", "Разрыв"],
        [Text.Off] = ["Kapalı", "Off", "Выкл"],
        [Text.Full] = ["Tam", "Full", "Целое"],
        [Text.Color] = ["Renk", "Color", "Цвет"],
        [Text.Opacity] = ["Opaklık", "Opacity", "Видимость"],
        [Text.Outline] = ["Kontur", "Outline", "Контур"],
        [Text.CustomCrosshair] = ["Özel nişangâh", "Custom crosshair", "Свой прицел"],
        [Text.ImageShown] = ["Şu an ekranda özel nişangâhın var, buradaki çizim değil.", "Your custom crosshair is on screen now, not this drawing.", "Сейчас на экране свой прицел, а не этот рисунок."],
        [Text.UseDrawing] = ["Bu çizimi kullan", "Use this drawing", "Использовать рисунок"],
        [Text.Position] = ["Ekrandaki yeri", "Position on screen", "Место на экране"],
        [Text.PickImageFirst] = ["Önce bir PNG seç", "Pick a PNG first", "Сначала выберите PNG"],
        [Text.ToCenter] = ["Ortala", "Center", "По центру"],
        [Text.MoveHint] = ["Görseli tutup sürükle. Seçiliyken ok tuşları 1 piksel, Shift + ok tuşları 10 piksel kaydırır.", "Drag the image. When it is selected, arrow keys move it 1 pixel and Shift + arrow keys move it 10.", "Перетащите изображение. Когда оно выбрано, стрелки сдвигают его на 1 пиксель, Shift + стрелки на 10."],
        [Text.MoveImage] = ["Görselin konumu", "Image position", "Положение изображения"],
        [Text.UseImage] = ["Bu görseli kullan", "Use this image", "Использовать"],
        [Text.UseImageNote] = ["Kapatınca çizdiğin nişangâha döner.", "Turn off to go back to your drawn crosshair.", "Выключите, чтобы вернуть нарисованный прицел."],
        [Text.Image] = ["Görsel", "Image", "Изображение"],
        [Text.Look] = ["Görünüm", "Look", "Вид"],
        [Text.NoImage] = ["Görsel seçilmedi", "No image selected", "Изображение не выбрано"],
        [Text.NoImageNote] = ["Bilgisayarından bir PNG seç.", "Pick a PNG from your computer.", "Выберите PNG на компьютере."],
        [Text.ImageRejected] = ["Bu dosya olmadı. En fazla 1024 × 1024 boyutunda bir PNG seç.", "That file can’t be used. Pick a PNG up to 1024 × 1024.", "Этот файл не подходит. Выберите PNG до 1024 × 1024."],
        [Text.Remove] = ["Kaldır", "Remove", "Убрать"],
        [Text.Browse] = ["Gözat", "Browse", "Обзор"],
        [Text.Unsaved] = ["Kaydedilmemiş nişangâh", "Unsaved crosshair", "Несохранённый прицел"],
        [Text.UnsavedNote] = ["Henüz kaydedilmedi", "Not saved as a preset yet", "Ещё не сохранён"],
        [Text.Saved] = ["Kaydedildi", "Saved", "Сохранено"],
        [Text.ChangedSinceSave] = ["Son kayıttan sonra değişti", "Changed since last save", "Изменён после сохранения"],
        [Text.SaveAsNew] = ["Yeni olarak kaydet", "Save as new preset", "Сохранить как новый"],
        [Text.Update] = ["Güncelle", "Update", "Обновить"],
        [Text.Reset] = ["Sıfırla", "Reset", "Сбросить"],
        [Text.SaveCurrent] = ["+ Şu ankini kaydet", "+ Save current", "+ Сохранить текущий"],
        [Text.PresetCount] = ["Kayıtlı nişangâh: {0}", "Saved crosshairs: {0}", "Сохранено прицелов: {0}"],
        [Text.Share] = ["Paylaş (dosyaya kaydet)", "Share (save to a file)", "Поделиться (сохранить в файл)"],
        [Text.Import] = ["İçe aktar", "Import", "Импорт"],
        [Text.ExportAll] = ["Tümünü dışa aktar", "Export all", "Экспорт всех"],
        [Text.SavedTo] = ["{0} dosyasına kaydedildi", "Saved to {0}", "Сохранено в {0}"],
        [Text.PresetsAdded] = ["{0} nişangâh eklendi", "Crosshairs added: {0}", "Добавлено прицелов: {0}"],
        [Text.ImportFailed] = ["Bu dosya açılamadı. Reticle'dan kaydedilmiş bir .reticle dosyası seç.", "That file can’t be opened. Pick a .reticle file saved from Reticle.", "Не удалось открыть файл. Выберите файл .reticle, сохранённый в Reticle."],
        [Text.ExportFailed] = ["{0} kaydedilemedi. Başka bir klasör dene.", "{0} can’t be saved. Try another folder.", "Не удалось сохранить {0}. Выберите другую папку."],
        [Text.ExportImageMissing] = ["Hiçbir şey kaydedilmedi, “{0}” nişangâhının görseli bulunamadı.", "Nothing was saved, the image of “{0}” is missing.", "Ничего не сохранено: изображение «{0}» не найдено."],
        [Text.Apply] = ["Uygula", "Apply", "Применить"],
        [Text.Rename] = ["Yeniden adlandır", "Rename", "Переименовать"],
        [Text.ReplaceWithCurrent] = ["Şu ankiyle değiştir", "Replace with current", "Заменить текущим"],
        [Text.Delete] = ["Sil", "Delete", "Удалить"],
        [Text.NoPresets] = ["Henüz kayıt yok. Düzenleyicide bir nişangâh tasarlayıp kaydet.", "No presets yet. Design a crosshair in the Editor and save it.", "Пресетов пока нет. Создайте прицел в редакторе и сохраните его."],
        [Text.NewPresetName] = ["Nişangâh {0}", "Crosshair {0}", "Прицел {0}"],
        [Text.Language] = ["Dil", "Language", "Язык"],
        [Text.LanguageNote] = ["Hemen uygulanır, yeniden başlatma gerekmez.", "Applies right away, no restart needed.", "Применяется сразу, без перезапуска."],
        [Text.StartWithWindows] = ["Windows ile başlat", "Start with Windows", "Запускать вместе с Windows"],
        [Text.StartWithWindowsNote] = ["Bilgisayar açılınca Reticle arka planda hazır olur.", "Reticle is ready in the background when your PC starts.", "Reticle будет готов в фоне после включения компьютера."],
        [Text.ScreenNote] = ["Nişangâhın görüneceği ekrana tıkla.", "Click the screen that should show the crosshair.", "Нажмите на экран, где нужен прицел."],
        [Text.Screen] = ["Ekran", "Screen", "Экран"],
        [Text.MainScreen] = ["Ana ekran", "Main screen", "Основной"],
        [Text.Shortcut] = ["Göster / gizle kısayolu", "Show / hide shortcut", "Показать / скрыть прицел"],
        [Text.ShortcutNote] = ["Değiştirmek için kutuya tıkla ve yeni tuşlara bas.", "Click the box and press the new keys to change it.", "Нажмите на поле и введите новое сочетание."],
        [Text.PressKeys] = ["Tuşlara bas…", "Press keys…", "Нажмите клавиши…"],
        [Text.ShortcutNeedsModifier] = ["Ctrl, Alt veya Shift ile birlikte kullan.", "Combine it with Ctrl, Alt or Shift.", "Используйте вместе с Ctrl, Alt или Shift."],
        [Text.ShortcutTaken] = ["{0} başka bir programda kullanılıyor. Eski kısayol geçerli kaldı.", "{0} is used by another program. Your old shortcut still works.", "{0} занято другой программой. Прежнее сочетание работает."],
        [Text.ShortcutUnavailable] = ["{0} başka bir programda kullanılıyor. Ayarlardan başka bir kısayol seç.", "{0} is used by another program. Pick another shortcut in Settings.", "{0} занято другой программой. Выберите другое сочетание в настройках."],
        [Text.Default] = ["Varsayılan", "Default", "По умолчанию"],
        [Text.Updates] = ["Güncellemeler", "Updates", "Обновления"],
        [Text.UpdateVersion] = ["Kurulu sürüm: {0}", "Installed version: {0}", "Установленная версия: {0}"],
        [Text.UpdateCheck] = ["Güncellemeleri denetle", "Check for updates", "Проверить обновления"],
        [Text.UpdateChecking] = ["Güncellemeler denetleniyor…", "Checking for updates…", "Проверка обновлений…"],
        [Text.UpdateDownloading] = ["Güncelleme indiriliyor… %{0}", "Downloading the update… {0}%", "Загрузка обновления… {0}%"],
        [Text.UpdateNone] = ["En yeni sürümü kullanıyorsun.", "You have the latest version.", "У вас последняя версия."],
        [Text.UpdateReady] = ["{0} sürümü hazır.", "Version {0} is ready.", "Версия {0} готова."],
        [Text.UpdateRestart] = ["Yeniden başlat ve güncelle", "Restart and update", "Перезапустить и обновить"],
        [Text.UpdateFailed] = ["Güncelleme alınamadı. Bağlantını kontrol edip yeniden dene.", "Couldn’t check for updates. Check your connection and try again.", "Не удалось получить обновление. Проверьте соединение и повторите."],
        [Text.AboutVersion] = ["Sürüm {0} · made by dkderler", "Version {0} · made by dkderler", "Версия {0} · made by dkderler"],
        [Text.AboutWhat] = ["Reticle nedir?", "What is Reticle?", "Что такое Reticle?"],
        [Text.AboutWhatText] = ["Reticle, oyununun üstünde ekranın tam ortasına bir nişangâh koyar. Küçük ve hızlıdır, çok az bellek kullanır. Sadece ekranın üstüne bir görüntü çizer; oyunlarını okumaz ve değiştirmez.", "Reticle puts a crosshair at the exact center of your screen, on top of your game. It is tiny and fast and uses very little memory. It only draws an image over your screen and does not read or change your games.", "Reticle выводит прицел точно в центре экрана поверх игры. Программа маленькая и быстрая и почти не занимает память. Она только рисует изображение на экране, не читает и не изменяет ваши игры."],
        [Text.AboutHow] = ["Nasıl kullanılır?", "How to use it", "Как пользоваться"],
        [Text.AboutStep1] = ["Düzenleyicide çizgileri, merkez şeklini, halkayı ve rengi ayarla.", "Set the lines, center shape, ring and color in the Editor.", "Настройте линии, центр, кольцо и цвет в редакторе."],
        [Text.AboutStep2] = ["Beğendiklerini kaydet, tek tıkla aralarında geçiş yap.", "Save your favorites and switch between them with one click.", "Сохраняйте любимые прицелы и переключайтесь одним щелчком."],
        [Text.AboutStep3] = ["Kısayolla nişangâhı istediğin an göster veya gizle.", "Show or hide the crosshair anytime with the shortcut.", "Показывайте и скрывайте прицел сочетанием клавиш."],
        [Text.AboutStep4] = ["Reticle sistem tepsisinde çalışır. Çıkmak için simgesine sağ tıkla.", "Reticle lives in the system tray. Right-click its icon to exit.", "Reticle работает в системном трее. Для выхода щёлкните значок правой кнопкой."],
        [Text.AboutStep5] = ["Dil, başlangıç ve kısayol için Ayarlar’a bak.", "Find language, startup and shortcut in Settings.", "Язык, автозапуск и сочетание клавиш находятся в настройках."],
        [Text.AboutThanks] = ["Reticle’ı kullandığın için teşekkürler.", "Thank you for using Reticle.", "Спасибо, что пользуетесь Reticle."],
        [Text.TrayShowHide] = ["Göster / gizle", "Show / hide", "Показать / скрыть"],
        [Text.TrayExit] = ["Çıkış", "Exit", "Выход"],
        [Text.SettingsMissing] = ["Ayarlar penceresi bulunamadı. Reticle’ı yeniden kurmayı dene.", "The settings window is missing. Try reinstalling Reticle.", "Окно настроек не найдено. Попробуйте переустановить Reticle."],
        [Text.SaveFailed] = ["Ayarlar kaydedilemiyor. Diskte yer olduğunu kontrol et.", "Your settings can’t be saved. Check that your disk has free space.", "Не удаётся сохранить настройки. Проверьте свободное место на диске."],
    };

    public static string Get(string language, Text key)
    {
        var translations = Table[key];
        return translations[Array.IndexOf(Codes, Codes.Contains(language) ? language : Fallback)];
    }

    /// <summary>"tr-TR" gibi bir Windows dil adını desteklenen dile çevirir.</summary>
    public static string Detect(string windowsLanguage)
    {
        var code = windowsLanguage.Split('-')[0].ToLowerInvariant();
        return Codes.Contains(code) ? code : Fallback;
    }
}
