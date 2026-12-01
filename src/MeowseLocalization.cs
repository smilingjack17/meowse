using System;
using System.Collections.ObjectModel;

namespace Meowse
{
    internal enum UiText
    {
        DesktopCat, ChoosePhoto, ResetPhoto, Size, Small, Medium, Large,
        PauseInput, ResumeInput, ClickThrough, Language, Quit,
        PhotoTitle, ImageFiles, TrackingError, PhotoOpenError, PhotoResetError, LanguageSaveError
    }

    internal sealed class UiLanguage
    {
        internal static readonly ReadOnlyCollection<UiLanguage> All = Array.AsReadOnly(new[] {
            new UiLanguage("en", "English",
                "Desktop cat", "Choose your cat…", "Use the illustrated cat", "Size", "Small", "Medium", "Large",
                "Pause keyboard and mouse tracking", "Resume keyboard and mouse tracking", "Click through", "Language", "Quit",
                "Choose a cat image", "PNG and JPEG images",
                "Keyboard and mouse tracking could not be changed.",
                "The image could not be opened. Choose a local PNG or JPEG file up to 24 MB and 2048 × 2048 pixels.",
                "The saved cat image could not be removed.",
                "The language changed for this session. The preference could not be saved."),
            new UiLanguage("tr", "Türkçe",
                "Masaüstü kedisi", "Kendi kedini seç…", "Çizim kediye dön", "Boyut", "Küçük", "Orta", "Büyük",
                "Klavye ve fare takibini duraklat", "Klavye ve fare takibini sürdür", "Tıklamaları alttaki pencereye geçir", "Dil", "Çıkış",
                "Kedinin görselini seç", "PNG ve JPEG görselleri",
                "Klavye ve fare takibi değiştirilemedi.",
                "Görsel açılamadı. En fazla 24 MB ve 2048 × 2048 piksel boyutunda yerel bir PNG veya JPEG seç.",
                "Kayıtlı kedi görseli silinemedi.",
                "Dil bu oturum için değiştirildi. Dil tercihi kaydedilemedi."),
            new UiLanguage("de", "Deutsch",
                "Desktop-Katze", "Eigenes Katzenbild wählen…", "Gezeichnete Katze verwenden", "Größe", "Klein", "Mittel", "Groß",
                "Tastatur- und Mauserkennung pausieren", "Tastatur- und Mauserkennung fortsetzen", "Klicks durchlassen", "Sprache", "Beenden",
                "Katzenbild auswählen", "PNG- und JPEG-Bilder",
                "Die Tastatur- und Mauserkennung konnte nicht geändert werden.",
                "Das Bild konnte nicht geöffnet werden. Wähle eine lokale PNG- oder JPEG-Datei mit höchstens 24 MB und 2048 × 2048 Pixeln.",
                "Das gespeicherte Katzenbild konnte nicht entfernt werden.",
                "Die Sprache wurde für diese Sitzung geändert. Die Einstellung konnte nicht gespeichert werden."),
            new UiLanguage("fr", "Français",
                "Chat de bureau", "Choisir votre chat…", "Utiliser le chat illustré", "Taille", "Petite", "Moyenne", "Grande",
                "Suspendre le suivi du clavier et de la souris", "Reprendre le suivi du clavier et de la souris", "Laisser passer les clics", "Langue", "Quitter",
                "Choisir une image de chat", "Images PNG et JPEG",
                "Le suivi du clavier et de la souris n’a pas pu être modifié.",
                "Impossible d’ouvrir l’image. Choisissez un fichier PNG ou JPEG local de 24 Mo et 2048 × 2048 pixels au maximum.",
                "L’image de chat enregistrée n’a pas pu être supprimée.",
                "La langue a changé pour cette session. La préférence n’a pas pu être enregistrée."),
            new UiLanguage("es", "Español",
                "Gato de escritorio", "Elige tu gato…", "Usar el gato ilustrado", "Tamaño", "Pequeño", "Mediano", "Grande",
                "Pausar el seguimiento del teclado y el ratón", "Reanudar el seguimiento del teclado y el ratón", "Dejar pasar los clics", "Idioma", "Salir",
                "Elige una imagen de un gato", "Imágenes PNG y JPEG",
                "No se pudo cambiar el seguimiento del teclado y el ratón.",
                "No se pudo abrir la imagen. Elige un archivo PNG o JPEG local de hasta 24 MB y 2048 × 2048 píxeles.",
                "No se pudo eliminar la imagen guardada del gato.",
                "El idioma cambió para esta sesión. No se pudo guardar la preferencia."),
            new UiLanguage("pt-BR", "Português (Brasil)",
                "Gato de área de trabalho", "Escolha seu gato…", "Usar o gato ilustrado", "Tamanho", "Pequeno", "Médio", "Grande",
                "Pausar o rastreamento do teclado e do mouse", "Retomar o rastreamento do teclado e do mouse", "Deixar os cliques passarem", "Idioma", "Sair",
                "Escolha uma imagem de gato", "Imagens PNG e JPEG",
                "Não foi possível alterar o rastreamento do teclado e do mouse.",
                "Não foi possível abrir a imagem. Escolha um arquivo PNG ou JPEG local de até 24 MB e 2048 × 2048 pixels.",
                "Não foi possível remover a imagem de gato salva.",
                "O idioma mudou nesta sessão. Não foi possível salvar a preferência."),
            new UiLanguage("zh-Hans", "简体中文",
                "桌面猫咪", "选择你的猫咪…", "使用插画猫咪", "大小", "小", "中", "大",
                "暂停跟踪键盘和鼠标", "继续跟踪键盘和鼠标", "点击穿透", "语言", "退出",
                "选择猫咪图片", "PNG 和 JPEG 图片",
                "无法更改键盘和鼠标的跟踪状态。",
                "无法打开图片。请选择本地 PNG 或 JPEG 文件，大小不超过 24 MB，宽高均不超过 2048 像素。",
                "无法删除已保存的猫咪图片。",
                "本次会话的语言已更改，但无法保存语言偏好。"),
            new UiLanguage("ja", "日本語",
                "デスクトップ猫", "猫の画像を選ぶ…", "イラストの猫に戻す", "サイズ", "小", "中", "大",
                "キーボードとマウスの追跡を一時停止", "キーボードとマウスの追跡を再開", "クリックを背面に通す", "言語", "終了",
                "猫の画像を選ぶ", "PNG および JPEG 画像",
                "キーボードとマウスの追跡を切り替えられませんでした。",
                "画像を開けませんでした。24 MB 以下、2048 × 2048 ピクセル以内のローカル PNG または JPEG を選んでください。",
                "保存した猫の画像を削除できませんでした。",
                "このセッションの言語を変更しましたが、設定を保存できませんでした。")
        });

        private readonly string[] text;
        internal readonly string Code;
        internal readonly string Name;

        private UiLanguage(string code, string name, params string[] text)
        {
            if (text.Length != Enum.GetValues(typeof(UiText)).Length)
                throw new ArgumentException("Incomplete UI translation for " + code);
            Code = code;
            Name = name;
            this.text = text;
        }

        internal static UiLanguage FromCode(string code)
        {
            string preference = (code ?? "").Trim();
            foreach (UiLanguage language in All)
                if (String.Equals(language.Code, preference, StringComparison.OrdinalIgnoreCase)) return language;
            return All[0];
        }

        internal string this[UiText key] { get { return text[(int)key]; } }
    }
}
