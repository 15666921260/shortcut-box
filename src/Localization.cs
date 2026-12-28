using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShortcutBox
{
    /// <summary>
    /// Tiny built-in localization table. Four languages: Simplified Chinese, English, Russian, Korean.
    /// </summary>
    public static class Lang
    {
        public const string Zh = "zh-CN";
        public const string En = "en";
        public const string Ru = "ru";
        public const string Ko = "ko";
        public const string Ja = "ja";

        public static readonly string[] Codes = new string[] { Zh, En, Ru, Ko, Ja };

        private static readonly Dictionary<string, string[]> map = new Dictionary<string, string[]>();
        private static int currentIndex = 0;

        public static string Current { get { return Codes[currentIndex]; } }
        public static int CurrentIndex { get { return currentIndex; } }
        public static IEnumerable<string> Keys { get { return map.Keys; } }

        static Lang()
        {
            Build();
        }

        public static string DetectDefault()
        {
            try
            {
                string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                if (two == "zh") return Zh;
                if (two == "ru") return Ru;
                if (two == "ko") return Ko;
                if (two == "ja") return Ja;
                if (two == "en") return En;
            }
            catch { }
            return En;
        }

        public static string NormalizeCode(string code)
        {
            string c = (code ?? "").Trim().ToLowerInvariant();
            if (c.StartsWith("zh")) return Zh;
            if (c.StartsWith("ru")) return Ru;
            if (c.StartsWith("ko")) return Ko;
            if (c.StartsWith("ja")) return Ja;
            if (c.StartsWith("en")) return En;
            return DetectDefault();
        }

        public static void Set(string code)
        {
            string c = NormalizeCode(code);
            for (int i = 0; i < Codes.Length; i++)
            {
                if (Codes[i] == c) { currentIndex = i; return; }
            }
            currentIndex = 0;
        }

        public static string NativeName(string code)
        {
            switch (NormalizeCode(code))
            {
                case Zh: return "简体中文";
                case Ru: return "Русский";
                case Ko: return "한국어";
                case Ja: return "日本語";
                default: return "English";
            }
        }

        public static int IndexOf(string code)
        {
            string c = NormalizeCode(code);
            for (int i = 0; i < Codes.Length; i++)
                if (Codes[i] == c) return i;
            return 0;
        }

        // Font family that renders the selected language most naturally.
        public static string FontFamilyName
        {
            get
            {
                switch (Codes[currentIndex])
                {
                    case Zh: return "Microsoft YaHei UI";
                    case Ko: return "Malgun Gothic";
                    case Ja: return "Yu Gothic UI";
                    default: return "Segoe UI";
                }
            }
        }

        public static string T(string key)
        {
            string[] arr;
            if (map.TryGetValue(key, out arr)) return arr[currentIndex];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(key), args);
        }

        private static void Add(string key, string zh, string en, string ru, string ko, string ja)
        {
            map[key] = new string[] { zh, en, ru, ko, ja };
        }

        private static void Build()
        {
            // ---------- common ----------
            Add("app_name", "快捷盒子", "ShortcutBox", "ShortcutBox", "ShortcutBox", "ShortcutBox");
            Add("ok", "确定", "OK", "ОК", "확인", "OK");
            Add("cancel", "取消", "Cancel", "Отмена", "취소", "キャンセル");
            Add("close", "关闭", "Close", "Закрыть", "닫기", "閉じる");
            Add("exit_app", "退出程序", "Exit", "Выход", "종료", "終了");
            Add("exit_tooltip",
                "退出程序（关闭所有窗口）",
                "Exit ShortcutBox (close all windows)",
                "Выйти из ShortcutBox (закрыть все окна)",
                "ShortcutBox 종료 (모든 창 닫기)",
                "ShortcutBox を終了（すべてのウィンドウを閉じる）");
            Add("minimize", "最小化", "Minimize", "Свернуть", "최소화", "最小化");
            Add("theme_to_dark", "切换到深色模式", "Switch to dark mode", "Тёмная тема", "다크 모드로 전환", "ダークモードに切り替え");
            Add("theme_to_light", "切换到浅色模式", "Switch to light mode", "Светлая тема", "라이트 모드로 전환", "ライトモードに切り替え");
            Add("language_tooltip", "语言：{0}", "Language: {0}", "Язык: {0}", "언어: {0}", "言語：{0}");
            Add("default_group_name", "分组", "Group", "Группа", "그룹", "グループ");
            Add("default_shortcut_name", "快捷方式", "Shortcut", "Ярлык", "바로 가기", "ショートカット");
            Add("unnamed_group", "未命名分组", "Unnamed group", "Группа без названия", "이름 없는 그룹", "無名グループ");
            Add("storage_corrupt_warning",
                "数据文件读取失败，已备份原文件并重新开始。\n{0}",
                "Failed to read the data file. The original was backed up and the app started fresh.\n{0}",
                "Не удалось прочитать файл данных. Создана резервная копия, приложение запущено с пустыми данными.\n{0}",
                "데이터 파일을 읽지 못했습니다. 원본을 백업한 뒤 새로 시작합니다.\n{0}", "データファイルを読み込めませんでした。元のファイルをバックアップし、空のデータで開始します。\\n{0}");
            Add("unhandled_error", "程序遇到一个错误：\n{0}", "An unexpected error occurred:\n{0}", "Произошла ошибка:\n{0}", "프로그램에서 오류가 발생했습니다:\n{0}", "エラーが発生しました：\\n{0}");
            Add("already_running_no_pipe",
                "快捷盒子已经在运行，但无法与已有窗口通信。\n请在任务管理器中结束旧的 ShortcutBox 进程后重试。",
                "ShortcutBox is already running, but it cannot be reached.\nPlease end the old ShortcutBox process in Task Manager and try again.",
                "ShortcutBox уже запущен, но не отвечает.\nЗавершите старый процесс ShortcutBox в Диспетчере задач и повторите попытку.",
                "ShortcutBox가 이미 실행 중이지만 연결할 수 없습니다.\n작업 관리자에서 기존 ShortcutBox 프로세스를 종료한 후 다시 시도하세요.", "ShortcutBox は既に実行中ですが、応答がありません。\\nタスク マネージャーで古い ShortcutBox プロセスを終了してから、もう一度お試しください。");
            Add("save_failed", "保存数据失败：\n{0}", "Failed to save data:\n{0}", "Не удалось сохранить данные:\n{0}", "데이터를 저장하지 못했습니다:\n{0}", "データの保存に失敗しました：\\n{0}");
            Add("create_entry_failed", "创建桌面入口失败：\n{0}", "Failed to create the desktop entry:\n{0}", "Не удалось создать ярлык на рабочем столе:\n{0}", "바탕 화면 바로 가기를 만들지 못했습니다:\n{0}", "デスクトップ エントリの作成に失敗しました：\\n{0}");
            Add("change_icon_failed", "更换图标失败：\n{0}", "Failed to change the icon:\n{0}", "Не удалось изменить значок:\n{0}", "아이콘을 변경하지 못했습니다:\n{0}", "アイコンの変更に失敗しました：\\n{0}");
            Add("icon_error_bad_image",
                "无法读取图片文件。请使用 PNG、JPG、BMP、GIF 或 ICO 格式的图片。",
                "Cannot read the image file. Use PNG, JPG, BMP, GIF or ICO.",
                "Не удалось прочитать изображение. Используйте PNG, JPG, BMP, GIF или ICO.",
                "이미지 파일을 읽을 수 없습니다. PNG, JPG, BMP, GIF, ICO 형식을 사용하세요.", "画像ファイルを読み込めません。PNG、JPG、BMP、GIF、ICO 形式を使用してください。");
            Add("icon_error_extract",
                "无法从该文件提取图标。请换一个文件或图标序号重试。",
                "Cannot extract an icon from this file. Try another file or icon index.",
                "Не удалось извлечь значок из файла. Попробуйте другой файл или индекс.",
                "이 파일에서 아이콘을 추출할 수 없습니다. 다른 파일이나 아이콘 번호로 다시 시도하세요.", "このファイルからアイコンを抽出できません。別のファイルまたはアイコン番号でお試しください。");
            Add("wscript_missing",
                "系统中找不到 WScript.Shell，无法创建快捷方式。",
                "WScript.Shell is not available, so the shortcut cannot be created.",
                "WScript.Shell недоступен, поэтому ярлык создать нельзя.",
                "WScript.Shell을 찾을 수 없어 바로 가기를 만들 수 없습니다.", "WScript.Shell が見つからないため、ショートカットを作成できません。");
            Add("new_group_default_name", "新分组", "New group", "Новая группа", "새 그룹", "新しいグループ");

            // ---------- group window ----------
            Add("group_subtitle", "{0} 个快捷方式  ·  双击图标打开", "{0} shortcuts  ·  Double-click to open", "Ярлыки: {0}  ·  Двойной щелчок — открыть", "바로 가기 {0}개  ·  두 번 클릭하여 열기", "ショートカット {0} 個  ·  ダブルクリックで開く");
            Add("btn_add", "＋  添加", "＋  Add", "＋  Добавить", "＋  추가", "＋  追加");
            Add("btn_create_entry", "创建桌面入口", "Create desktop entry", "Создать ярлык", "바탕 화면 항목 만들기", "デスクトップに作成");
            Add("btn_update_entry", "更新桌面入口", "Update desktop entry", "Обновить ярлык", "바탕 화면 항목 업데이트", "デスクトップを更新");
            Add("btn_change_group_icon", "更换图标", "Change icon", "Сменить значок", "아이콘 변경", "アイコン変更");
            Add("btn_manage_group", "管理分组", "Manage groups", "Управление", "그룹 관리", "グループ管理");
            Add("tip_add",
                "添加程序、快捷方式或文件（也可以直接把文件拖进窗口）",
                "Add programs, shortcuts or files (you can also drag them into this window)",
                "Добавляйте программы, ярлыки и файлы (или перетащите их в окно)",
                "프로그램, 바로 가기, 파일 추가 (창으로 직접 끌어다 놓아도 됩니다)", "プログラム、ショートカット、ファイルを追加（ウィンドウへ直接ドラッグも可能）");
            Add("tip_group_icon", "更换当前分组的图标", "Change the icon of this group", "Изменить значок этой группы", "이 그룹의 아이콘 변경", "このグループのアイコンを変更");
            Add("tip_manage", "打开分组管理窗口", "Open the group manager", "Открыть окно управления группами", "그룹 관리 창 열기", "グループ管理ウィンドウを開く");
            Add("status_saved", "已保存", "Saved", "Сохранено", "저장됨", "保存しました");
            Add("status_opened", "已打开：{0}", "Opened: {0}", "Открыто: {0}", "열림: {0}", "開きました：{0}");
            Add("status_install_opened", "已打开安装目录", "Install folder opened", "Папка установки открыта", "설치 폴더를 열었습니다", "インストール フォルダーを開きました");
            Add("status_icon_changed", "已更换图标：{0}", "Icon changed: {0}", "Значок изменён: {0}", "아이콘 변경됨: {0}", "アイコンを変更しました：{0}");
            Add("status_icon_reset", "已恢复默认图标：{0}", "Default icon restored: {0}", "Значок по умолчанию восстановлен: {0}", "기본 아이콘 복원됨: {0}", "既定のアイコンに戻しました：{0}");
            Add("status_removed", "已移除：{0}", "Removed: {0}", "Удалено: {0}", "제거됨: {0}", "削除しました：{0}");
            Add("status_entry_ready", "桌面入口已准备好：{0}", "Desktop entry ready: {0}", "Ярлык на рабочем столе готов: {0}", "바탕 화면 항목 준비됨: {0}", "デスクトップ エントリの準備ができました：{0}");
            Add("status_entry_failed", "创建桌面入口失败", "Failed to create desktop entry", "Не удалось создать ярлык на рабочем столе", "바탕 화면 항목을 만들지 못했습니다", "デスクトップ エントリの作成に失敗しました");
            Add("menu_add_item", "＋  添加程序或快捷方式…", "＋  Add program or shortcut…", "＋  Добавить программу или ярлык…", "＋  프로그램 또는 바로 가기 추가…", "＋  プログラムまたはショートカットを追加…");
            Add("menu_open", "打开", "Open", "Открыть", "열기", "開く");
            Add("open_install_dir", "打开安装目录", "Open install folder", "Открыть папку установки", "설치 폴더 열기", "インストール フォルダーを開く");
            Add("menu_run_admin", "以管理员身份运行", "Run as administrator", "Запустить от имени администратора", "관리자 권한으로 실행", "管理者として実行");
            Add("menu_rename", "重命名", "Rename", "Переименовать", "이름 바꾸기", "名前の変更");
            Add("menu_change_icon", "更换图标…", "Change icon…", "Изменить значок…", "아이콘 변경…", "アイコンの変更…");
            Add("menu_reset_icon", "恢复默认图标", "Restore default icon", "Вернуть значок по умолчанию", "기본 아이콘 복원", "既定のアイコンに戻す");
            Add("menu_properties", "属性…", "Properties…", "Свойства…", "속성…", "プロパティ…");
            Add("menu_remove_item", "从分组中移除", "Remove from group", "Убрать из группы", "그룹에서 제거", "グループから削除");
            Add("entry_tip_update",
                "更新这个分组在桌面上的入口（名称、位置和图标）",
                "Update this group's desktop entry (name, location and icon)",
                "Обновить ярлык группы на рабочем столе (имя, расположение и значок)",
                "이 그룹의 바탕 화면 항목 업데이트 (이름, 위치, 아이콘)", "このグループのデスクトップ エントリを更新（名前、場所、アイコン）");
            Add("entry_tip_create",
                "在桌面上创建当前分组的入口，双击即可打开本窗口",
                "Create a desktop entry for this group; double-click it to open this window",
                "Создать ярлык группы на рабочем столе — двойной щелчок откроет это окно",
                "이 그룹의 바탕 화면 항목을 만듭니다. 두 번 클릭하면 이 창이 열립니다", "このグループのデスクトップ エントリを作成します。ダブルクリックでこのウィンドウが開きます");
            Add("footer_group",
                "双击打开  ·  拖动排序  ·  右键更多操作  ·  F2 重命名",
                "Double-click to open  ·  Drag to reorder  ·  Right-click for more  ·  F2 to rename",
                "Двойной щелчок — открыть  ·  Перетащите для сортировки  ·  ПКМ — меню  ·  F2 — переименовать",
                "두 번 클릭: 열기  ·  끌어서 정렬  ·  오른쪽 클릭: 더 보기  ·  F2: 이름 바꾸기", "ダブルクリックで開く  ·  ドラッグで並べ替え  ·  右クリックでその他  ·  F2 で名前変更");
            Add("add_dialog_title", "添加快捷方式到「{0}」", "Add shortcuts to \"{0}\"", "Добавить ярлыки в «{0}»", "\"{0}\"에 바로 가기 추가", "「{0}」にショートカットを追加");
            Add("add_dialog_filter",
                "快捷方式与程序|*.lnk;*.exe;*.url;*.bat;*.cmd;*.msi|所有文件|*.*",
                "Shortcuts and programs|*.lnk;*.exe;*.url;*.bat;*.cmd;*.msi|All files|*.*",
                "Ярлыки и программы|*.lnk;*.exe;*.url;*.bat;*.cmd;*.msi|Все файлы|*.*",
                "바로 가기 및 프로그램|*.lnk;*.exe;*.url;*.bat;*.cmd;*.msi|모든 파일|*.*", "ショートカットとプログラム|*.lnk;*.exe;*.url;*.bat;*.cmd;*.msi|すべてのファイル|*.*");
            Add("status_added", "已添加 {0} 个快捷方式", "Added {0} shortcut(s)", "Добавлено ярлыков: {0}", "바로 가기 {0}개 추가됨", "ショートカットを {0} 個追加しました");
            Add("status_added_dup", "，跳过 {0} 个重复项", ", skipped {0} duplicate(s)", ", пропущено дубликатов: {0}", ", 중복 {0}개 건너뜀", "、重複 {0} 個をスキップ");
            Add("status_added_fail", "，{0} 个无法添加", ", {0} could not be added", ", не удалось добавить: {0}", ", {0}개 추가 실패", "、{0} 個を追加できませんでした");
            Add("status_all_duplicates", "这些快捷方式已经在当前分组中了", "These shortcuts are already in this group", "Эти ярлыки уже есть в группе", "이 바로 가기들은 이미 이 그룹에 있습니다", "これらのショートカットは既にこのグループにあります");
            Add("status_some_failed", "有 {0} 个文件无法添加", "{0} file(s) could not be added", "Не удалось добавить файлов: {0}", "파일 {0}개를 추가하지 못했습니다", "{0} 個のファイルを追加できませんでした");
            Add("confirm_remove_item",
                "确定要从分组「{0}」中移除「{1}」吗？\n\n只会移除这个快捷方式，不会卸载对应软件。",
                "Remove \"{1}\" from the group \"{0}\"?\n\nThis only removes the shortcut; the app will not be uninstalled.",
                "Убрать «{1}» из группы «{0}»?\n\nЯрлык будет удалён, но программа останется установленной.",
                "\"{0}\" 그룹에서 \"{1}\"을(를) 제거할까요?\n\n바로 가기만 제거되며 프로그램은 삭제되지 않습니다.", "グループ「{0}」から「{1}」を削除しますか？\\n\\nショートカットのみ削除され、プログラムはアンインストールされません。");
            Add("confirm_remove_item_title", "移除快捷方式", "Remove shortcut", "Удаление ярлыка", "바로 가기 제거", "ショートカットを削除");

            // ---------- icon grid / group list ----------
            Add("grid_empty_title", "这里还没有快捷方式", "No shortcuts here yet", "Здесь пока нет ярлыков", "아직 바로 가기가 없습니다", "ショートカットはまだありません");
            Add("grid_empty_sub",
                "点击上方「＋ 添加」，或把桌面上的快捷方式拖进来",
                "Click \"＋ Add\" above, or drag shortcuts from your desktop here",
                "Нажмите «＋ Добавить» выше или перетащите сюда ярлыки с рабочего стола",
                "위의 \"＋ 추가\"를 누르거나 바탕 화면의 바로 가기를 여기로 끌어다 놓으세요", "上の「＋ 追加」をクリックするか、デスクトップのショートカットをここへドラッグしてください");
            Add("grid_drop_overlay", "松开鼠标，添加到当前分组", "Release to add to this group", "Отпустите, чтобы добавить в группу", "놓으면 이 그룹에 추가됩니다", "離すとこのグループに追加します");
            Add("list_sub_created", "{0} 个快捷方式  ·  桌面入口已创建", "{0} shortcuts  ·  desktop entry created", "Ярлыки: {0}  ·  ярлык на рабочем столе создан", "바로 가기 {0}개  ·  바탕 화면 항목 생성됨", "ショートカット {0} 個  ·  デスクトップ エントリ作成済み");
            Add("list_sub_missing", "{0} 个快捷方式  ·  尚未创建桌面入口", "{0} shortcuts  ·  no desktop entry", "Ярлыки: {0}  ·  ярлык на рабочем столе не создан", "바로 가기 {0}개  ·  바탕 화면 항목 없음", "ショートカット {0} 個  ·  デスクトップ エントリ未作成");
            Add("list_empty_title", "还没有分组", "No groups yet", "Групп пока нет", "아직 그룹이 없습니다", "グループはまだありません");
            Add("list_empty_sub",
                "点击下方「＋ 新建分组」，在桌面上创建第一个分类入口",
                "Click \"＋ New group\" below to create your first desktop folder entry",
                "Нажмите «＋ Новая группа» ниже, чтобы создать первый ярлык на рабочем столе",
                "아래 \"＋ 새 그룹\"을 눌러 첫 번째 바탕 화면 항목을 만드세요", "下の「＋ 新規グループ」をクリックして、最初のデスクトップ エントリを作成しましょう");

            // ---------- dialogs ----------
            Add("new_group_checkbox", "同时在桌面创建分组入口", "Also create a desktop entry for this group", "Создать ярлык группы на рабочем столе", "바탕 화면에 그룹 바로 가기도 만들기", "デスクトップにもグループのエントリを作成する");
            Add("error_name_empty", "名称不能为空", "Name cannot be empty", "Имя не может быть пустым", "이름을 입력하세요", "名前を入力してください");
            Add("error_name_long", "名称不能超过 40 个字符", "Name cannot exceed 40 characters", "Имя не должно превышать 40 символов", "이름은 40자를 넘을 수 없습니다", "名前は 40 文字以内で入力してください");
            Add("icon_picker_title", "更换图标", "Change Icon", "Изменение значка", "아이콘 변경", "アイコンの変更");
            Add("icon_picker_subtitle", "为「{0}」选择新的图标", "Choose a new icon for \"{0}\"", "Выберите новый значок для «{0}»", "\"{0}\"의 새 아이콘 선택", "「{0}」の新しいアイコンを選択");
            Add("icon_opt_image_title", "从图片文件选择", "Choose an image file", "Выбрать файл изображения", "이미지 파일에서 선택", "画像ファイルから選択");
            Add("icon_opt_image_sub", "支持 PNG、JPG、ICO、BMP、GIF 图片", "PNG, JPG, ICO, BMP and GIF are supported", "Поддерживаются PNG, JPG, ICO, BMP, GIF", "PNG, JPG, ICO, BMP, GIF 지원", "PNG、JPG、ICO、BMP、GIF に対応");
            Add("icon_opt_image_glyph", "图", "IMG", "Ф", "이", "画");
            Add("icon_opt_program_title", "从程序或图标库提取", "Extract from a program or icon library", "Извлечь из программы или библиотеки", "프로그램 또는 아이콘 라이브러리에서 추출", "プログラムまたはアイコン ライブラリから抽出");
            Add("icon_opt_program_sub", "支持 EXE、DLL、ICO 文件，可自由选择图标", "Pick any icon from EXE, DLL or ICO files", "Значок из файлов EXE, DLL или ICO на выбор", "EXE, DLL, ICO 파일에서 아이콘 선택", "EXE、DLL、ICO ファイルからアイコンを選択");
            Add("icon_opt_program_glyph", "程", "APP", "Пр", "앱", "プ");
            Add("icon_opt_reset_title", "恢复默认图标", "Restore default icon", "Вернуть значок по умолчанию", "기본 아이콘 복원", "既定のアイコンに戻す");
            Add("icon_opt_reset_sub", "使用程序原本的图标", "Use the program's original icon", "Использовать исходный значок программы", "프로그램의 원래 아이콘 사용", "プログラム本来のアイコンを使用");
            Add("icon_opt_reset_glyph", "↺", "↺", "↺", "↺", "↺");
            Add("props_title", "属性", "Properties", "Свойства", "속성", "プロパティ");
            Add("props_subtitle", "查看快捷方式的目标位置和安装目录", "View the shortcut's target and install folder", "Цель ярлыка и папка установки", "바로 가기의 대상 위치와 설치 폴더 확인", "ショートカットのリンク先とインストール フォルダーを表示");
            Add("prop_name", "名称", "Name", "Имя", "이름", "名前");
            Add("prop_target", "目标程序", "Target", "Цель", "대상", "リンク先");
            Add("prop_args", "启动参数", "Arguments", "Аргументы", "실행 인수", "起動引数");
            Add("prop_workdir", "工作目录", "Working folder", "Рабочая папка", "작업 폴더", "作業フォルダー");
            Add("prop_installdir", "安装目录", "Install folder", "Папка установки", "설치 폴더", "インストール フォルダー");
            Add("prop_source", "原始快捷方式", "Source shortcut", "Исходный ярлык", "원본 바로 가기", "元のショートカット");
            Add("prop_none_args", "（无）", "(none)", "(нет)", "(없음)", "（なし）");
            Add("prop_none_workdir", "（未指定）", "(not specified)", "(не задана)", "(지정되지 않음)", "（未指定）");
            Add("prop_no_installdir", "（没有可查看的安装目录）", "(no install folder available)", "(папка установки недоступна)", "(표시할 설치 폴더 없음)", "（表示できるインストール フォルダーがありません）");
            Add("prop_no_source", "（直接添加，不是来自快捷方式）", "(added directly, not from a shortcut)", "(добавлено напрямую, не из ярлыка)", "(바로 가기가 아닌 직접 추가)", "（ショートカットからではなく直接追加）");
            Add("props_copy_target", "复制目标路径", "Copy target path", "Копировать путь", "대상 경로 복사", "リンク先をコピー");
            Add("props_copied", "已复制目标路径到剪贴板", "Target path copied to clipboard", "Путь цели скопирован в буфер обмена", "대상 경로를 클립보드에 복사했습니다", "リンク先をクリップボードにコピーしました");
            Add("props_copy_failed", "复制失败，剪贴板暂时不可用", "Copy failed: clipboard is unavailable", "Не удалось скопировать: буфер обмена недоступен", "복사하지 못했습니다: 클립보드를 사용할 수 없습니다", "コピーできませんでした：クリップボードを利用できません");

            // ---------- manager window ----------
            Add("manager_subtitle",
                "把常用软件整理成桌面上的分类入口",
                "Organize your apps into folder-style desktop entries",
                "Соберите программы в папки-ярлыки на рабочем столе",
                "자주 쓰는 프로그램을 바탕 화면의 폴더형 항목으로 정리하세요", "よく使うプログラムをデスクトップのフォルダー型エントリに整理");
            Add("btn_new_group", "＋ 新建分组", "＋ New group", "＋ Новая группа", "＋ 새 그룹", "＋ 新規グループ");
            Add("tip_new_group", "新建一个分类，并自动在桌面创建入口（Ctrl+N）", "Create a group and a desktop entry for it (Ctrl+N)", "Создать группу и ярлык на рабочем столе (Ctrl+N)", "새 그룹을 만들고 바탕 화면 항목도 생성 (Ctrl+N)", "新しいグループを作成し、デスクトップ エントリも自動作成（Ctrl+N）");
            Add("btn_delete", "删除", "Delete", "Удалить", "삭제", "削除");
            Add("btn_change_icon", "更换图标", "Change icon", "Значок", "아이콘 변경", "アイコン変更");
            Add("tip_change_icon_mgr", "更换当前分组的图标", "Change the icon of the selected group", "Изменить значок выбранной группы", "선택한 그룹의 아이콘 변경", "選択したグループのアイコンを変更");
            Add("btn_rename", "重命名", "Rename", "Переименовать", "이름 바꾸기", "名前の変更");
            Add("tip_rename", "重命名当前分组（F2）", "Rename the selected group (F2)", "Переименовать выбранную группу (F2)", "선택한 그룹 이름 바꾸기 (F2)", "選択したグループの名前を変更（F2）");
            Add("btn_open_group", "打开分组", "Open", "Открыть", "그룹 열기", "開く");
            Add("tip_open_group", "打开选中的分组（双击或按 Enter 也可以）", "Open the selected group (or double-click / press Enter)", "Открыть выбранную группу (двойной щелчок или Enter)", "선택한 그룹 열기 (더블 클릭 또는 Enter)", "選択したグループを開く（ダブルクリックまたは Enter でも可）");
            Add("menu_open_group", "打开分组", "Open group", "Открыть группу", "그룹 열기", "グループを開く");
            Add("menu_remove_entry", "移除桌面入口", "Remove desktop entry", "Удалить ярлык с рабочего стола", "바탕 화면 항목 제거", "デスクトップ エントリを削除");
            Add("menu_open_data_folder", "打开数据文件夹", "Open data folder", "Открыть папку данных", "데이터 폴더 열기", "データ フォルダーを開く");
            Add("menu_delete_group", "删除分组", "Delete group", "Удалить группу", "그룹 삭제", "グループを削除");
            Add("tip_entry_update_mgr",
                "更新这个分组的桌面入口（名称、位置和图标）",
                "Update this group's desktop entry (name, location and icon)",
                "Обновить ярлык группы (имя, расположение и значок)",
                "이 그룹의 바탕 화면 항목 업데이트 (이름, 위치, 아이콘)", "このグループのデスクトップ エントリを更新（名前、場所、アイコン）");
            Add("tip_entry_create_mgr",
                "在桌面上为这个分组创建入口，双击即可打开",
                "Create a desktop entry for this group; double-click it to open",
                "Создать ярлык группы на рабочем столе — двойной щелчок откроет её",
                "이 그룹의 바탕 화면 항목 생성 — 두 번 클릭하면 열림", "このグループのデスクトップ エントリを作成します。ダブルクリックで開きます");
            Add("tip_entry_select_first", "请先选择一个分组", "Select a group first", "Сначала выберите группу", "먼저 그룹을 선택하세요", "先にグループを選択してください");
            Add("footer_manager",
                "双击打开分组  ·  右键更多操作  ·  数据保存在本机",
                "Double-click to open  ·  Right-click for more  ·  Data stays on this PC",
                "Двойной щелчок — открыть  ·  ПКМ — меню  ·  Данные хранятся локально",
                "두 번 클릭: 그룹 열기  ·  오른쪽 클릭: 더 보기  ·  데이터는 이 PC에 저장", "ダブルクリックでグループを開く  ·  右クリックでその他  ·  データはこの PC に保存");
            Add("new_group_dialog_title", "新建分组", "New Group", "Новая группа", "새 그룹", "新しいグループ");
            Add("new_group_dialog_subtitle",
                "给分类起个名字，例如「办公软件」「开发工具」",
                "Name your group, e.g. \"Office\" or \"Dev Tools\"",
                "Введите название группы, например «Офис» или «Инструменты»",
                "그룹 이름을 입력하세요. 예: \"사무용\", \"개발 도구\"", "グループ名を入力してください（例：「オフィス」「開発ツール」）");
            Add("status_group_created",
                "已创建分组「{0}」，可在新窗口中添加快捷方式",
                "Created group \"{0}\". You can add shortcuts in the new window.",
                "Группа «{0}» создана. Добавьте ярлыки в новом окне.",
                "\"{0}\" 그룹을 만들었습니다. 새 창에서 바로 가기를 추가하세요.", "グループ「{0}」を作成しました。新しいウィンドウでショートカットを追加できます");
            Add("status_entry_updated", "桌面入口已更新：{0}", "Desktop entry updated: {0}", "Ярлык на рабочем столе обновлён: {0}", "바탕 화면 항목 업데이트됨: {0}", "デスクトップ エントリを更新しました：{0}");
            Add("status_entry_created", "桌面入口已创建：{0}", "Desktop entry created: {0}", "Ярлык на рабочем столе создан: {0}", "바탕 화면 항목 생성됨: {0}", "デスクトップ エントリを作成しました：{0}");
            Add("confirm_remove_entry",
                "确定要移除桌面上的「{0}」入口吗？\n\n分组和其中的快捷方式不受影响，之后可以随时重新创建入口。",
                "Remove the desktop entry \"{0}\"?\n\nThe group and its shortcuts are not affected; you can recreate the entry anytime.",
                "Удалить ярлык «{0}» с рабочего стола?\n\nГруппа и её ярлыки останутся; ярлык можно создать снова в любой момент.",
                "바탕 화면의 \"{0}\" 항목을 제거할까요?\n\n그룹과 바로 가기는 그대로 유지되며, 언제든 다시 만들 수 있습니다.", "デスクトップの「{0}」エントリを削除しますか？\\n\\nグループとショートカットはそのまま残り、いつでも再作成できます。");
            Add("confirm_remove_entry_title", "移除桌面入口", "Remove desktop entry", "Удаление ярлыка с рабочего стола", "바탕 화면 항목 제거", "デスクトップ エントリを削除");
            Add("status_entry_removed", "已移除桌面入口：「{0}」", "Removed desktop entry: \"{0}\"", "Ярлык на рабочем столе удалён: «{0}»", "바탕 화면 항목 제거됨: \"{0}\"", "デスクトップ エントリを削除しました：「{0}」");
            Add("rename_group_title", "重命名分组", "Rename Group", "Переименовать группу", "그룹 이름 바꾸기", "グループ名の変更");
            Add("rename_group_subtitle", "输入新的分组名称", "Enter a new name for the group", "Введите новое название группы", "새 그룹 이름을 입력하세요", "新しいグループ名を入力してください");
            Add("status_renamed", "已重命名为「{0}」", "Renamed to \"{0}\"", "Новое название: «{0}»", "이름이 \"{0}\"(으)로 변경되었습니다", "「{0}」に名前を変更しました");
            Add("status_group_icon_changed", "已更换分组图标：「{0}」", "Group icon changed: \"{0}\"", "Значок группы изменён: «{0}»", "그룹 아이콘 변경됨: \"{0}\"", "グループのアイコンを変更しました：「{0}」");
            Add("confirm_delete_group",
                "确定要删除分组「{0}」吗？\n\n分组内的 {1} 个快捷方式记录会一并删除（不会卸载任何软件），桌面入口也会被移除。",
                "Delete the group \"{0}\"?\n\nIts {1} shortcut record(s) will be removed (no apps will be uninstalled), and its desktop entry will also be removed.",
                "Удалить группу «{0}»?\n\nВсе ярлыки в ней ({1}) будут удалены (программы не удаляются), ярлык с рабочего стола также будет убран.",
                "\"{0}\" 그룹을 삭제할까요?\n\n그룹의 바로 가기 {1}개가 함께 삭제되며(프로그램은 제거되지 않음) 바탕 화면 항목도 제거됩니다.", "グループ「{0}」を削除しますか？\\n\\nグループ内のショートカット {1} 個の記録も削除され（プログラムはアンインストールされません）、デスクトップ エントリも削除されます。");
            Add("confirm_delete_group_title", "删除分组", "Delete Group", "Удаление группы", "그룹 삭제", "グループを削除");
            Add("status_group_deleted", "已删除分组：「{0}」", "Group deleted: \"{0}\"", "Группа удалена: «{0}»", "그룹 삭제됨: \"{0}\"", "グループを削除しました：「{0}」");

            // ---------- file pickers ----------
            Add("pick_image_title", "选择图片或图标文件", "Choose an image or icon file", "Выберите изображение или файл значка", "이미지 또는 아이콘 파일 선택", "画像またはアイコン ファイルを選択");
            Add("pick_image_filter",
                "图片与图标文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|程序图标|*.exe;*.dll|所有文件|*.*",
                "Image and icon files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|Program icons|*.exe;*.dll|All files|*.*",
                "Изображения и значки|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|Значки программ|*.exe;*.dll|Все файлы|*.*",
                "이미지 및 아이콘 파일|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|프로그램 아이콘|*.exe;*.dll|모든 파일|*.*", "画像とアイコン ファイル|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|プログラム アイコン|*.exe;*.dll|すべてのファイル|*.*");

            // ---------- shell actions ----------
            Add("launch_no_path", "这个快捷方式没有可用的启动路径。", "This shortcut has no launch path.", "У ярлыка нет пути для запуска.", "이 바로 가기에는 실행 경로가 없습니다.", "このショートカットには起動先のパスがありません。");
            Add("msg_cannot_open", "无法打开", "Cannot Open", "Не удалось открыть", "열 수 없음", "開けません");
            Add("target_missing",
                "找不到目标程序：\n{0}\n\n它可能已被卸载或移动。\n可以移除这个快捷方式后重新添加。",
                "Cannot find the target program:\n{0}\n\nIt may have been uninstalled or moved.\nRemove this shortcut and add it again.",
                "Не удалось найти программу:\n{0}\n\nВозможно, она удалена или перемещена.\nУдалите ярлык и добавьте его снова.",
                "대상 프로그램을 찾을 수 없습니다:\n{0}\n\n프로그램이 제거되었거나 이동되었을 수 있습니다.\n이 바로 가기를 제거한 뒤 다시 추가하세요.", "リンク先のプログラムが見つかりません：\\n{0}\\n\\nアンインストールまたは移動された可能性があります。\\nこのショートカットを削除して、もう一度追加してください。");
            Add("cannot_open_item", "无法打开「{0}」。\n\n{1}", "Cannot open \"{0}\".\n\n{1}", "Не удалось открыть «{0}».\n\n{1}", "\"{0}\"을(를) 열 수 없습니다.\n\n{1}", "「{0}」を開けません。\\n\\n{1}");
            Add("store_app_no_install_dir",
                "这个快捷方式指向系统应用或商店应用，没有可查看的安装目录。",
                "This shortcut points to a system or Store app and has no install folder to show.",
                "Этот ярлык указывает на системное приложение или приложение из Магазина — папки установки нет.",
                "이 바로 가기는 시스템 또는 스토어 앱을 가리키며 표시할 설치 폴더가 없습니다.", "このショートカットはシステム アプリまたはストア アプリを指しているため、表示できるインストール フォルダーがありません。");
            Add("msg_install_dir", "安装目录", "Install Folder", "Папка установки", "설치 폴더", "インストール フォルダー");
            Add("no_install_dir_found", "没有找到这个快捷方式的安装目录。\n\n目标：{0}", "No install folder was found for this shortcut.\n\nTarget: {0}", "Не удалось определить папку установки ярлыка.\n\nЦель: {0}", "이 바로 가기의 설치 폴더를 찾을 수 없습니다.\n\n대상: {0}", "このショートカットのインストール フォルダーが見つかりませんでした。\\n\\nリンク先：{0}");
            Add("install_dir_missing", "安装目录不存在：\n{0}\n\n软件可能已被卸载或移动。", "The install folder does not exist:\n{0}\n\nThe app may have been uninstalled or moved.", "Папка установки не существует:\n{0}\n\nВозможно, программа удалена или перемещена.", "설치 폴더가 존재하지 않습니다:\n{0}\n\n프로그램이 제거되었거나 이동되었을 수 있습니다.", "インストール フォルダーが存在しません：\\n{0}\\n\\nプログラムがアンインストールまたは移動された可能性があります。");
            Add("cannot_open_install_dir", "无法打开安装目录：\n{0}", "Cannot open the install folder:\n{0}", "Не удалось открыть папку установки:\n{0}", "설치 폴더를 열 수 없습니다:\n{0}", "インストール フォルダーを開けません：\\n{0}");
        }
    }
}
