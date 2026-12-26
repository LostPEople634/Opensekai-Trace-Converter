namespace OpenSekaiTraceTool
{
    /// <summary>界面多语言（中文简体 / 中文繁体 / English / Русский）</summary>
    public static class L
    {
        public const string ZhHans = "zh-Hans";
        public const string ZhHant = "zh-Hant";
        public const string En = "en";
        public const string Ru = "ru";

        public static string Lang = ZhHans;

        private static readonly Dictionary<string, string[]> Table = new();

        private static void A(string key, string zh, string tw, string en, string ru)
            => Table[key] = new[] { zh, tw, en, ru };

        static L()
        {
            A("app_title", "OpenSekai Trace 一键转换器  v1.9 单文件保护版    by 豆包工作,@辣椒油助燃", "OpenSekai Trace 一鍵轉換器  v1.9 單檔保護版    by 豆包工作,@辣椒油助燃", "OpenSekai Trace Converter  v1.9 Single-File Protected    by 豆包工作,@辣椒油助燃", "OpenSekai Trace — конвертер  v1.9 защищённый    by 豆包工作,@辣椒油助燃");

            // 顶部
            A("library", "谱面库：", "譜面庫：", "Score library:", "Папка нот:");
            A("refresh", "刷新曲库 (F5)", "重新整理 (F5)", "Refresh (F5)", "Обновить (F5)");
            A("browse", "浏览…", "瀏覽…", "Browse…", "Обзор…");
            A("mode_classic", "经典控件模式", "傳統控制項模式", "Classic controls", "Классика");
            A("mode_modern", "Win11 控件模式", "Win11 控制項模式", "Win11 controls", "Стиль Win11");
            A("settings", "设置", "設定", "Settings", "Настройки");
            A("browse_desc", "选择 OpenSekai 的 CustomMusicScores 文件夹", "選擇 OpenSekai 的 CustomMusicScores 資料夾", "Pick the OpenSekai CustomMusicScores folder", "Выберите папку CustomMusicScores");

            // 列表列
            A("col_title", "谱面", "譜面", "Chart", "Ноты");
            A("col_diff", "难度", "難度", "Difficulty", "Сложность");
            A("col_audio", "音频", "音訊", "Audio", "Аудио");
            A("col_notes", "音符总数", "音符總數", "Notes", "Всего нот");
            A("col_tap", "点击", "點擊", "Tap", "Тапы");
            A("col_flick", "上滑", "上滑", "Flick", "Флики");
            A("col_head", "长条头", "長條頭", "Hold head", "Голова");
            A("col_tail", "长条尾", "長條尾", "Hold tail", "Хвост");
            A("col_trace", "已是Trace", "已是Trace", "Trace", "Trace");

            // 选项
            A("opt_group", " 转换选项 ", " 轉換選項 ", " Options ", " Опции ");
            A("chk_tap", "点击键 → Trace（绿线）", "點擊鍵 → Trace（綠線）", "Tap notes → Trace (green line)", "Тапы → Trace (зелёная линия)");
            A("chk_flick", "上滑键 → Trace（带箭头红线）", "上滑鍵 → Trace（帶箭頭紅線）", "Flicks → Trace (red with arrow)", "Флики → Trace (с стрелкой)");
            A("chk_head", "长条开头 → Trace 长条", "長條開頭 → Trace 長條", "Hold head → Trace hold", "Голова холда → Trace");
            A("chk_tail", "长条结尾 → Trace 结尾", "長條結尾 → Trace 結尾", "Hold tail → Trace tail", "Хвост холда → Trace");
            A("rb_keep", "颜色跟随原谱", "顏色跟隨原譜", "Keep original color", "Сохранить цвет");
            A("rb_green", "全部普通（绿）", "全部普通（綠）", "All normal (green)", "Все обычные (зелёные)");
            A("rb_yellow", "全部黄色（CRITICAL）", "全部黃色（CRITICAL）", "All yellow (CRITICAL)", "Все жёлтые (CRITICAL)");
            A("chk_backup", "转换前自动备份 score.json", "轉換前自動備份 score.json", "Back up score.json before converting", "Резервная копия score.json");
            A("chk_watch", "监视模式：新导入的谱面自动转换", "監視模式：新匯入的譜面自動轉換", "Watch mode: auto-convert newly imported charts", "Слежение: автоконверт новых нот");

            // 按钮
            A("convert", "一键转换选中", "一鍵轉換選中", "Convert selected", "Конвертировать");
            A("preview", "预览（不修改）", "預覽（不修改）", "Preview (no changes)", "Предпросмотр");
            A("restore", "还原最近备份", "還原最近備份", "Restore last backup", "Восстановить копию");
            A("select_all", "全选 / 全不选", "全選 / 全不選", "Select all / none", "Выбрать все / снять");
            A("open_lib", "打开谱面库文件夹", "開啟譜面庫資料夾", "Open score folder", "Открыть папку нот");
            A("audio_audit", "音频体检 / 修复", "音訊檢查 / 修復", "Audio check / fix", "Проверка аудио");
            A("audio_convert", "音频转换…", "音訊轉換…", "Convert audio…", "Конвертировать аудио…");

            // 状态 / 提示
            A("st_missing", "未找到谱面库", "未找到譜面庫", "Library not found", "Папка не найдена");
            A("st_ok", "共 {0} 个可读谱面", "共 {0} 個可讀譜面", "{0} readable charts", "Нот: {0}");
            A("st_ok_skip", "，{0} 个跳过", "，{0} 個跳過", ", {0} skipped", ", пропущено: {0}");
            A("st_audio_bad", "\n{0} 个音频有问题", "\n{0} 個音訊有問題", "\n{0} audio problem(s)", "\nПроблем с аудио: {0}");
            A("st_converted", "已转换 {0} 个谱面", "已轉換 {0} 個譜面", "Converted {0} chart(s)", "Сконвертировано: {0}");
            A("st_est", "预计改动 {0} 个音符", "預計改動 {0} 個音符", "{0} notes will change", "Будет изменено нот: {0}");
            A("audio_bad_tag", " ⚠不支持", " ⚠不支援", " ⚠unsupported", " ⚠нет поддержки");
            A("audio_missing_tag", "⚠文件缺失", "⚠檔案缺失", "⚠missing", "⚠нет файла");
            A("tip_audio_problem", "音频问题：{0}\nOpenSekai 只支持 .ogg / .mp3 / .wav，否则点『开始游玩/自动游玩』会报找不到音频文件。",
                "音訊問題：{0}\nOpenSekai 只支援 .ogg / .mp3 / .wav，否則點『開始遊玩/自動遊玩』會報找不到音訊檔案。",
                "Audio problem: {0}\nOpenSekai only supports .ogg / .mp3 / .wav, otherwise Play reports a missing audio file.",
                "Проблема с аудио: {0}\nOpenSekai поддерживает только .ogg / .mp3 / .wav, иначе Play сообщит об отсутствии аудио.");
            A("log_lib_missing", "谱面库文件夹不存在：{0}", "譜面庫資料夾不存在：{0}", "Score folder not found: {0}", "Папка нот не найдена: {0}");
            A("log_no_lib", "没有找到谱面库，请点『浏览…』选择 CustomMusicScores 文件夹。", "沒有找到譜面庫，請點『瀏覽…』選擇 CustomMusicScores 資料夾。",
                "No score library found. Click Browse… and pick the CustomMusicScores folder.", "Папка нот не найдена. Нажмите «Обзор…» и выберите CustomMusicScores.");
            A("log_scan", "刷新完成：可读 {0} 个，跳过 {1} 个。（来源 {2}）", "重新整理完成：可讀 {0} 個，跳過 {1} 個。（來源 {2}）",
                "Refresh done: {0} readable, {1} skipped. (from {2})", "Обновлено: {0} нот, пропущено {1}. ({2})");
            A("log_scan_audio", "检出 {0} 个谱面音频有问题（标红），点『音频体检 / 修复』可查看并修复。", "偵測到 {0} 個譜面音訊有問題（標紅），點『音訊檢查 / 修復』可查看並修復。",
                "{0} chart(s) have audio problems (marked red). Use Audio check / fix.", "Проблемы с аудио у нот: {0} (отмечены красным). Используйте «Проверка аудио».");
            A("log_hint_f5", "提示：游戏里新导入谱面后，按 F5（或右上角『刷新曲库』）即可刷新列表。", "提示：遊戲裡新匯入譜面後，按 F5（或右上角『重新整理』）即可更新列表。",
                "Tip: after importing a chart in game, press F5 to refresh the list.", "Совет: после импорта нот в игре нажмите F5.");
            A("log_read_fail", "读取失败：{0} — {1}", "讀取失敗：{0} — {1}", "Read failed: {0} — {1}", "Ошибка чтения: {0} — {1}");
            A("log_need_select", "先勾选要处理的谱面（或点『全选 / 全不选』）。", "先勾選要處理的譜面（或點『全選 / 全不選』）。",
                "Select some charts first (or click Select all).", "Сначала выберите ноты.");
            A("log_preview", "预览：{0} 个谱面，将改动 点击 {1} + 上滑 {2} + 长条头 {3} + 长条尾 {4} = {5} 个音符（未修改文件）。",
                "預覽：{0} 個譜面，將改動 點擊 {1} + 上滑 {2} + 長條頭 {3} + 長條尾 {4} = {5} 個音符（未修改檔案）。",
                "Preview: {0} charts, tap {1} + flick {2} + hold head {3} + hold tail {4} = {5} notes (nothing written).",
                "Предпросмотр: {0} нот, тапы {1} + флики {2} + головы {3} + хвосты {4} = {5} (файлы не изменены).");
            A("log_no_options", "四个转换项都没勾，什么也不会改。", "四個轉換項都沒勾，什麼也不會改。",
                "No conversion option is checked, nothing to do.", "Ни одна опция не выбрана.");
            A("msg_convert_title", "确认转换", "確認轉換", "Confirm", "Подтверждение");
            A("msg_convert_body", "将对 {0} 个谱面执行 Trace 化转换。", "將對 {0} 個譜面執行 Trace 化轉換。",
                "Will convert {0} chart(s) to Trace.", "Будет конвертировано нот: {0}.");
            A("msg_backup_on", "\n\n转换前会自动备份 score.json，可随时还原。", "\n\n轉換前會自動備份 score.json，可隨時還原。",
                "\n\nscore.json will be backed up automatically.", "\n\nscore.json будет сохранён в резервную копию.");
            A("msg_backup_off", "\n\n⚠ 你没有开启备份，改动不可撤销！", "\n\n⚠ 你沒有開啟備份，改動不可撤銷！",
                "\n\n⚠ Backup is off, changes cannot be undone!", "\n\n⚠ Резервная копия выключена, отменить нельзя!");
            A("msg_convert_audio_warn", "\n\n⚠ 其中 {0} 个谱面的音频格式不被游戏支持（已标红），转换后照样进不了游玩，建议先点『音频体检 / 修复』。",
                "\n\n⚠ 其中 {0} 個譜面的音訊格式不被遊戲支援（標紅），轉換後照樣進不了遊玩，建議先點『音訊檢查 / 修復』。",
                "\n\n⚠ {0} of them have unsupported audio (red) and still won't play. Try Audio check / fix first.",
                "\n\n⚠ У {0} нот неподдерживаемое аудио (красные) — они не запустятся. Сначала «Проверка аудио».");
            A("msg_convert_tail", "\n\n建议先退出游戏/编辑器，避免谱面被游戏覆盖。继续吗？", "\n\n建議先退出遊戲/編輯器，避免譜面被遊戲覆蓋。繼續嗎？",
                "\n\nClose the game/editor first so your changes are not overwritten. Continue?", "\n\nЗакройте игру/редактор, чтобы изменения не перезаписались. Продолжить?");
            A("log_convert_item", "{0}：点击 {1} / 上滑 {2} / 长条头 {3} / 长条尾 {4}", "{0}：點擊 {1} / 上滑 {2} / 長條頭 {3} / 長條尾 {4}",
                "{0}: tap {1} / flick {2} / hold head {3} / hold tail {4}", "{0}: тапы {1} / флики {2} / головы {3} / хвосты {4}");
            A("log_convert_fail", "转换失败：{0} — {1}", "轉換失敗：{0} — {1}", "Convert failed: {0} — {1}", "Ошибка конверта: {0} — {1}");
            A("log_done", "完成：{0} 个谱面，共转换 {1} 个音符（点击 {2} / 上滑 {3} / 长条头 {4} / 长条尾 {5}）。",
                "完成：{0} 個譜面，共轉換 {1} 個音符（點擊 {2} / 上滑 {3} / 長條頭 {4} / 長條尾 {5}）。",
                "Done: {0} charts, {1} notes converted (tap {2} / flick {3} / hold head {4} / hold tail {5}).",
                "Готово: {0} нот, изменено {1} (тапы {2} / флики {3} / головы {4} / хвосты {5}).");
            A("log_need_restore", "先勾选要还原的谱面。", "先勾選要還原的譜面。", "Select charts to restore first.", "Выберите ноты для восстановления.");
            A("log_restore_none", "没有备份：{0}", "沒有備份：{0}", "No backup: {0}", "Нет резервной копии: {0}");
            A("log_restore_item", "已还原 {0}  ← {1}", "已還原 {0}  ← {1}", "Restored {0}  ← {1}", "Восстановлено {0}  ← {1}");
            A("log_restore_fail", "还原失败：{0} — {1}", "還原失敗：{0} — {1}", "Restore failed: {0} — {1}", "Ошибка восстановления: {0} — {1}");
            A("log_restore_done", "还原完成：{0} 个谱面。", "還原完成：{0} 個譜面。", "Restore done: {0} chart(s).", "Восстановлено: {0}.");
            A("log_watch_bad", "监视模式：谱面库路径无效。", "監視模式：譜面庫路徑無效。", "Watch mode: invalid path.", "Слежение: неверный путь.");
            A("log_watch_on", "监视模式已开启：之后新导入的谱面会自动转换。", "監視模式已開啟：之後新匯入的譜面會自動轉換。",
                "Watch mode on: newly imported charts are converted automatically.", "Слежение включено: новые ноты конвертируются автоматически.");
            A("log_watch_off", "监视模式已关闭。", "監視模式已關閉。", "Watch mode off.", "Слежение выключено.");
            A("log_watch_auto", "[监视] 自动转换 {0}：共 {1} 个音符", "[監視] 自動轉換 {0}：共 {1} 個音符",
                "[watch] auto-converted {0}: {1} notes", "[слежение] Автоконверт {0}: нот {1}");
            A("log_watch_fail", "[监视] 转换失败 {0} — {1}", "[監視] 轉換失敗 {0} — {1}", "[watch] convert failed {0} — {1}", "[слежение] ошибка {0} — {1}");

            // 音频体检
            A("audit_title", "音频体检", "音訊檢查", "Audio check", "Проверка аудио");
            A("audit_ok_body", "全部谱面的音频都正常，点『开始游玩』不会因为这个报错。", "全部譜面的音訊都正常，點『開始遊玩』不會因為這個報錯。",
                "All charts have valid audio. Play will not fail because of audio.", "У всех нот аудио в порядке.");
            A("log_audit_ok", "音频体检：全部谱面音频正常（都是 .ogg/.mp3/.wav 且文件存在）。", "音訊檢查：全部譜面音訊正常（都是 .ogg/.mp3/.wav 且檔案存在）。",
                "Audio check: all charts are fine (.ogg/.mp3/.wav and file exists).", "Проверка аудио: всё в порядке (.ogg/.mp3/.wav).");
            A("audit_head", "发现 {0} 个谱面音频有问题（这些谱面点『开始游玩/自动游玩』会报找不到音频文件）：", "發現 {0} 個譜面音訊有問題（這些譜面點『開始遊玩/自動遊玩』會報找不到音訊檔案）：",
                "{0} chart(s) have audio problems (Play reports a missing audio file):", "Проблемы с аудио у {0} нот (Play сообщит об отсутствии файла):");
            A("audit_ff_yes", "本机检测到 ffmpeg，可以直接把其中 {0} 个转成 mp3 并自动改 manifest（原文件保留，manifest 会备份）。", "本機偵測到 ffmpeg，可以直接把其中 {0} 個轉成 mp3 並自動改 manifest（原檔案保留，manifest 會備份）。",
                "ffmpeg found: can convert {0} of them to mp3 and update manifest automatically (originals kept).", "Найден ffmpeg: можно конвертировать {0} в mp3 и обновить manifest.");
            A("audit_ff_no", "本机没检测到 ffmpeg，无法自动转码；请手动把音频转成 mp3/ogg 后替换，并保证 manifest 里的 audioFileName 指向它。", "本機沒偵測到 ffmpeg，無法自動轉碼；請手動把音訊轉成 mp3/ogg 後替換，並保證 manifest 裡的 audioFileName 指向它。",
                "No ffmpeg found, automatic conversion is unavailable. Convert to mp3/ogg manually and point audioFileName to it.", "ffmpeg не найден. Конвертируйте в mp3/ogg вручную и укажите audioFileName.");
            A("audit_ask", "要现在修复吗？", "要現在修復嗎？", "Fix them now?", "Исправить сейчас?");
            A("log_fix_ok", "已修复 {0}：{1}", "已修復 {0}：{1}", "Fixed {0}: {1}", "Исправлено {0}: {1}");
            A("log_fix_fail", "修复失败 {0}：{1}", "修復失敗 {0}：{1}", "Fix failed {0}: {1}", "Ошибка исправления {0}: {1}");
            A("log_audit_done", "音频修复完成：{0}/{1} 个。回游戏里刷新曲库再试自动游玩。", "音訊修復完成：{0}/{1} 個。回遊戲裡重新整理再試自動遊玩。",
                "Audio fix done: {0}/{1}. Refresh the library in game and try Play again.", "Исправлено аудио: {0}/{1}. Обновите библиотеку в игре.");

            // 音频转换
            A("log_need_bad", "请先在列表里勾选一张音频格式不被支持的谱面（『音频』列标红的那种）。\n\n如果列表里没有标红的谱面，说明现在所有谱面的音频都正常，不需要转换。",
                "請先在列表裡勾選一張音訊格式不被支援的譜面（『音訊』欄標紅的那種）。\n\n如果列表裡沒有標紅的譜面，說明現在所有譜面的音訊都正常，不需要轉換。",
                "Select a chart whose audio format is unsupported (red in the Audio column).\n\nIf nothing is red, all charts are fine and no conversion is needed.",
                "Выберите ноты с неподдерживаемым аудио (красные в столбце «Аудио»).\n\nЕсли красных нет — всё в порядке.");
            A("log_all_supported", "你勾选的谱面（{0}）音频格式都是游戏支持的 .ogg/.mp3/.wav，不需要转换。\n\n『音频转换』只对音频是 m4a / flac 等不支持格式的谱面有效。",
                "你勾選的譜面（{0}）音訊格式都是遊戲支援的 .ogg/.mp3/.wav，不需要轉換。\n\n『音訊轉換』只對音訊是 m4a / flac 等不支援格式的譜面有效。",
                "Selected charts ({0}) already use .ogg/.mp3/.wav. Nothing to convert.\n\nAudio conversion only applies to m4a / flac etc.",
                "Выбранные ноты ({0}) уже .ogg/.mp3/.wav. Конвертация не нужна.");
            A("log_conv_participate", "音频转换：{0} 个谱面参与，结果见对话框日志。", "音訊轉換：{0} 個譜面參與，結果見對話框日誌。",
                "Audio conversion: {0} chart(s), see the dialog log.", "Конвертация аудио: нот {0}, см. журнал окна.");

            // 音频转换对话框
            A("cv_title", "音频转换 —— 选择输出格式", "音訊轉換 —— 選擇輸出格式", "Audio conversion — choose output format", "Конвертация аудио — выберите формат");
            A("cv_info_one", "谱面：{0}\n当前音频：{1}", "譜面：{0}\n目前音訊：{1}", "Chart: {0}\nCurrent audio: {1}", "Ноты: {0}\nТекущее аудио: {1}");
            A("cv_info_many", "共选中 {0} 个音频有问题的谱面，将逐个转换。", "共選中 {0} 個音訊有問題的譜面，將逐個轉換。",
                "{0} charts selected, converting one by one.", "Выбрано нот с проблемами аудио: {0}.");
            A("cv_engine_ff", "转换引擎：ffmpeg（已找到，三种格式都能转）", "轉換引擎：ffmpeg（已找到，三種格式都能轉）",
                "Engine: ffmpeg (found, all three formats supported)", "Движок: ffmpeg (найден, все три формата)");
            A("cv_engine_builtin", "转换引擎：ffmpeg 未找到 → 用 Windows 自带的媒体转换器（只能转 .mp3 / .wav）", "轉換引擎：ffmpeg 未找到 → 用 Windows 內建的媒體轉換器（只能轉 .mp3 / .wav）",
                "Engine: ffmpeg not found → Windows built-in transcoder (mp3 / wav only)", "Движок: ffmpeg не найден → встроенный транскодер Windows (только mp3 / wav)");
            A("cv_tip", "点一个格式，就按那个格式转换并替换进谱面（原音频保留，配置会备份）：", "點一個格式，就按那個格式轉換並替換進譜面（原音訊保留，設定會備份）：",
                "Click a format to convert and attach it to the chart (original kept, manifest backed up):", "Нажмите формат — файл будет сконвертирован и подключён к нотам:");
            A("cv_ogg_tip", "小体积，游戏原生支持", "小體積，遊戲原生支援", "Small, natively supported", "Маленький, поддерживается");
            A("cv_mp3_tip", "通用，推荐", "通用，推薦", "Universal, recommended", "Универсальный, рекомендуется");
            A("cv_wav_tip", "无损但文件很大", "無損但檔案很大", "Lossless but huge", "Без потерь, но большой");
            A("cv_close", "关闭", "關閉", "Close", "Закрыть");
            A("cv_start", "开始转换 {0} → .{1} …", "開始轉換 {0} → .{1} …", "Converting {0} → .{1} …", "Конвертация {0} → .{1} …");
            A("cv_ok_prefix", "成功：{0}", "成功：{0}", "OK: {0}", "Готово: {0}");
            A("cv_fail_prefix", "失败：{0}", "失敗：{0}", "Failed: {0}", "Ошибка: {0}");
            A("cv_done", "完成：{0}/{1} 个。回游戏里刷新曲库，再点『开始游玩』。", "完成：{0}/{1} 個。回遊戲裡重新整理，再點『開始遊玩』。",
                "Done: {0}/{1}. Refresh the library in game, then Play.", "Готово: {0}/{1}. Обновите библиотеку в игре и нажмите Play.");

            // 控件模式切换
            A("msg_switch_classic", "将把界面切换成经典控件（老式 Win32 外观）。\n\n是否重启并设置应用程序？", "將把介面切換成傳統控制項（舊式 Win32 外觀）。\n\n是否重新啟動並設定應用程式？",
                "Switch the UI to classic controls (old Win32 look).\n\nRestart and apply?", "Переключить на классические элементы (стиль Win32).\n\nПерезапустить?");
            A("msg_switch_modern", "将把界面切换回 Win11 控件模式（现代外观）。\n\n是否重启并设置应用程序？", "將把介面切換回 Win11 控制項模式（現代外觀）。\n\n是否重新啟動並設定應用程式？",
                "Switch the UI back to Win11 controls (modern look).\n\nRestart and apply?", "Вернуть элементы Win11 (современный вид).\n\nПерезапустить?");
            A("msg_switch_title", "切换界面模式", "切換介面模式", "Switch UI mode", "Режим интерфейса");
            A("msg_restart_fail", "重启失败，请手动重新打开程序：\n{0}", "重新啟動失敗，請手動重新開啟程式：\n{0}",
                "Restart failed, please reopen the app manually:\n{0}", "Не удалось перезапустить, откройте приложение вручную:\n{0}");
            A("msg_tip", "提示", "提示", "Notice", "Внимание");

            // 设置窗口
            A("set_title", "设置", "設定", "Settings", "Настройки");
            A("set_font", "字体：", "字型：", "Font:", "Шрифт:");
            A("set_size", "字号：", "字級：", "Size:", "Размер:");
            A("set_lang", "语言：", "語言：", "Language:", "Язык:");
            A("set_note", "经典控件模式下字体固定为老式宋体，且没有设置；如需改字体/语言请先切回 Win11 控件模式。",
                "傳統控制項模式下字型固定為舊式新細明體，且沒有設定；如需改字型/語言請先切回 Win11 控制項模式。",
                "In classic mode the font is fixed to the old SimSun face and settings are unavailable. Switch back to Win11 controls to change font or language.",
                "В классическом режиме шрифт фиксирован (SimSun), настройки недоступны. Вернитесь в режим Win11.");
            A("set_preview", "示例文字 Aa 谱面 Traces 123", "範例文字 Aa 譜面 Traces 123", "Sample text Aa Chart Traces 123", "Пример текста Aa Ноты Traces 123");
            A("ok", "确定", "確定", "OK", "OK");
            A("cancel", "取消", "取消", "Cancel", "Отмена");
            A("log_settings_applied", "设置已应用（字体/字号/语言）", "設定已套用（字型/字級/語言）", "Settings applied (font / size / language)", "Настройки применены (шрифт / размер / язык)");
            A("lang_zh", "中文（简体）", "中文（繁體）", "Chinese (Simplified)", "Китайский (упр.)");
            A("lang_tw", "繁体中文", "繁體中文", "Chinese (Traditional)", "Китайский (трад.)");
            A("lang_en", "英语", "英語", "English", "Английский");
            A("lang_ru", "俄语", "俄語", "Russian", "Русский");

            // ---------------- v1.7 谱面格式转换 ----------------
            A("cv2_btn", "谱面转换…", "譜面轉換…", "Convert chart…", "Конвертер…");
            A("cv2_title", "谱面格式转换（.sus / .sekai / .usc / .zip）", "譜面格式轉換（.sus / .sekai / .usc / .zip）", "Chart format converter (.sus / .sekai / .usc / .zip)", "Конвертер форматов (.sus / .sekai / .usc / .zip)");
            A("cv2_files", "要转换的谱面文件：", "要轉換的譜面檔案：", "Chart files to convert:", "Файлы для конвертации:");
            A("cv2_add", "添加文件…", "新增檔案…", "Add files…", "Добавить файлы…");
            A("cv2_clear", "清空列表", "清空清單", "Clear list", "Очистить список");
            A("cv2_target", "目标格式", "目標格式", "Target format", "Целевой формат");
            A("cv2_rb_sus", "SUS 谱面  .sus", "SUS 譜面  .sus", "SUS chart  .sus", "SUS  .sus");
            A("cv2_rb_sekai", "WebSekai 工程  .sekai", "WebSekai 工程  .sekai", "WebSekai project  .sekai", "Проект WebSekai  .sekai");
            A("cv2_rb_usc", "USC 谱面  .usc", "USC 譜面  .usc", "USC chart  .usc", "USC  .usc");
            A("cv2_rb_zip", "OpenSekai 谱面包  .zip", "OpenSekai 譜面包  .zip", "OpenSekai pack  .zip", "Пакет OpenSekai  .zip");
            A("cv2_out", "输出到：", "輸出到：", "Output to:", "Куда сохранить:");
            A("cv2_browse", "选择…", "選擇…", "Browse…", "Выбрать…");
            A("cv2_hint", ".sus / .usc 只有音符，不带音乐；转成 .zip / .sekai 时会让你选一个音频（.mp3/.ogg/.wav）。原文件不会被改动。", ".sus / .usc 只有音符，不帶音樂；轉成 .zip / .sekai 時會讓你選一個音訊（.mp3/.ogg/.wav）。原檔案不會被改動。", ".sus / .usc carry notes only, no audio; for .zip / .sekai you will be asked to pick an audio file (.mp3/.ogg/.wav). Original files are never modified.", ".sus / .usc содержат только ноты; для .zip / .sekai нужно выбрать аудио (.mp3/.ogg/.wav). Исходные файлы не изменяются.");
            A("cv2_convert", "开始转换", "開始轉換", "Convert", "Конвертировать");
            A("cv2_close", "关闭", "關閉", "Close", "Закрыть");
            A("cv2_filter", "支持的谱面 (*.sus;*.usc;*.zip;*.sekai;*.json)|*.sus;*.usc;*.zip;*.sekai;*.json|所有文件 (*.*)|*.*", "支援的譜面 (*.sus;*.usc;*.zip;*.sekai;*.json)|*.sus;*.usc;*.zip;*.sekai;*.json|所有檔案 (*.*)|*.*", "Charts (*.sus;*.usc;*.zip;*.sekai;*.json)|*.sus;*.usc;*.zip;*.sekai;*.json|All files (*.*)|*.*", "Ноты (*.sus;*.usc;*.zip;*.sekai;*.json)|*.sus;*.usc;*.zip;*.sekai;*.json|Все файлы (*.*)|*.*");
            A("cv2_audio_filter", "音频 (*.mp3;*.ogg;*.wav)|*.mp3;*.ogg;*.wav|所有文件 (*.*)|*.*", "音訊 (*.mp3;*.ogg;*.wav)|*.mp3;*.ogg;*.wav|所有檔案 (*.*)|*.*", "Audio (*.mp3;*.ogg;*.wav)|*.mp3;*.ogg;*.wav|All files (*.*)|*.*", "Аудио (*.mp3;*.ogg;*.wav)|*.mp3;*.ogg;*.wav|Все файлы (*.*)|*.*");
            A("cv2_pick_audio", "这些谱面里没有音乐，选一个音频文件（游戏只认 .mp3 / .ogg / .wav）", "這些譜面裡沒有音樂，選一個音訊檔案（遊戲只認 .mp3 / .ogg / .wav）", "These charts have no audio. Pick one (the game only accepts .mp3 / .ogg / .wav)", "В этих нотах нет аудио. Выберите файл (игра понимает только .mp3 / .ogg / .wav)");
            A("cv2_f_sekai", "WebSekai 工程 (.sekai)", "WebSekai 工程 (.sekai)", "WebSekai project (.sekai)", "Проект WebSekai (.sekai)");
            A("cv2_f_zip", "OpenSekai 谱面包 (.zip)", "OpenSekai 譜面包 (.zip)", "OpenSekai pack (.zip)", "Пакет OpenSekai (.zip)");
            A("cv2_sum", "共 {0} 个音符：单键 {1}、长条 {2} 条、关键 {3} 个", "共 {0} 個音符：單鍵 {1}、長條 {2} 條、關鍵 {3} 個", "{0} notes: {1} singles, {2} slides, {3} critical", "Нот: {0}; одиночных {1}, слайдов {2}, критических {3}");
            A("cv2_l_nofile", "还没添加文件", "還沒新增檔案", "No files added yet", "Файлы не добавлены");
            A("cv2_l_outfail", "输出文件夹无法创建：{0}", "輸出資料夾無法建立：{0}", "Cannot create output folder: {0}", "Не удалось создать папку: {0}");
            A("cv2_l_noaudio", "没有选择音频，已取消", "沒有選擇音訊，已取消", "No audio chosen — cancelled", "Аудио не выбрано — отменено");
            A("cv2_l_ok", "{0}（{1}）→ {2}：{3}", "{0}（{1}）→ {2}：{3}", "{0} ({1}) → {2}: {3}", "{0} ({1}) → {2}: {3}");
            A("cv2_l_fail", "{0} 转换失败：{1}", "{0} 轉換失敗：{1}", "{0} failed: {1}", "{0}: ошибка — {1}");
            A("cv2_l_done", "完成：成功 {0} 个，失败 {1} 个。输出在 {2}", "完成：成功 {0} 個，失敗 {1} 個。輸出在 {2}", "Done: {0} ok, {1} failed. Output in {2}", "Готово: успешно {0}, ошибок {1}. Папка: {2}");

            // ---------------- v1.7 舞萌 Simai 导出 ----------------
            A("cv2_rb_mai", "舞萌 Simai 文件夹（Visual MaiMai / MiaCode / AstroDX）", "舞萌 Simai 資料夾（Visual MaiMai / MiaCode / AstroDX）", "maimai Simai folder (Visual MaiMai / MiaCode / AstroDX)", "Папка maimai Simai (Visual MaiMai / MiaCode / AstroDX)");
            A("mai_panel", "舞萌键位设置（选择舞萌格式时生效）", "舞萌鍵位設定（選擇舞萌格式時生效）", "maimai key mapping (used for Simai)", "Назначение клавиш maimai (для Simai)");
            A("mai_mode1", "1. 全部放在同一个键：", "1. 全部放在同一個鍵：", "1. All notes on one button:", "1. Все ноты на одну кнопку:");
            A("mai_mode2", "2. 多键分配（按轨道高低映射，尽量用满 1–8）", "2. 多鍵分配（按軌道高低映射，盡量用滿 1–8）", "2. Spread across buttons (map by lane, use 1–8)", "2. Распределение по кнопкам (по дорожкам, 1–8)");
            A("mai_mode3", "3. 只用自定义的两个键：", "3. 只用自訂的兩個鍵：", "3. Use only two chosen buttons:", "3. Только две выбранные кнопки:");
            A("mai_level", "舞萌定数：", "舞萌定數：", "Level:", "Уровень:");
            A("mai_offset", "同步微调(ms)：", "同步微調(ms)：", "Sync trim (ms):", "Подстройка (мс):");
            A("mai_offset_tip", "已自动按每首歌的 filler/偏移对齐；仍不同步时再微调：正值音符延后，负值音符提前。", "已自動按每首歌的 filler/偏移對齊；仍不同步時再微調：正值音符延後，負值音符提前。", "Auto-aligned by each song's filler/offset. Trim only if still off: + delays notes, − advances them.", "Автовыравнивание по filler/offset каждой песни. Подстройка: + задерживает ноты, − ускоряет.");
            A("mai_l_ok", "{0} → 舞萌文件夹：{1}", "{0} → 舞萌資料夾：{1}", "{0} → maimai folder: {1}", "{0} → папка maimai: {1}");
            A("mai_l_stat", "Tap {0}、Break {1}、Hold {2}、Touch {3}、TouchHold {4}；跳过装饰/隐藏/中段 {5}，溢出 {6}", "Tap {0}、Break {1}、Hold {2}、Touch {3}、TouchHold {4}；跳過裝飾/隱藏/中段 {5}，溢出 {6}", "Tap {0}, Break {1}, Hold {2}, Touch {3}, TouchHold {4}; skipped {5}, overflow {6}", "Tap {0}, Break {1}, Hold {2}, Touch {3}, TouchHold {4}; пропущено {5}, переполнение {6}");

            // ---------------- v1.8.3 从曲库直接选择 ----------------
            A("cv2_lib", "从曲库选择…", "從曲庫選擇…", "Pick from library…", "Из библиотеки…");
            A("cv2_lib_title", "从曲库选择要转换的谱面（可多选）", "從曲庫選擇要轉換的譜面（可多選）", "Pick charts from your library (multi-select)", "Выберите ноты из библиотеки (можно несколько)");
            A("cv2_lib_empty", "曲库列表是空的，请先在主界面刷新曲库（F5）。", "曲庫列表是空的，請先在主界面重新整理曲庫（F5）。", "Library is empty — refresh it on the main screen first (F5).", "Библиотека пуста — обновите список на главном экране (F5).");
            A("cv2_lib_added", "已从曲库加入 {0} 个谱面", "已從曲庫加入 {0} 個譜面", "Added {0} chart(s) from library", "Добавлено из библиотеки: {0}");
            A("cv2_selectall", "全选", "全選", "Select all", "Выбрать все");
            A("cv2_add_sel", "添加选中", "加入選取", "Add selected", "Добавить выбранные");
            A("cv2_err_manifest", "压缩包里没有（或有多份）manifest.json，不是 OpenSekai 谱面包", "壓縮檔裡沒有（或多份）manifest.json，不是 OpenSekai 譜面包", "No single manifest.json — not an OpenSekai pack", "Нет одного manifest.json — это не пакет OpenSekai");
            A("cv2_err_version", "这个 OpenSekai 谱面包版本 {0} 暂不支持", "這個 OpenSekai 譜面包版本 {0} 暫不支援", "OpenSekai pack version {0} is not supported", "Версия пакета {0} не поддерживается");
            A("cv2_err_noscore", "谱面包里缺少 {0}", "譜面包裡缺少 {0}", "The pack is missing {0}", "В пакете нет {0}");
            A("cv2_err_badjson", "文件不是有效的 JSON", "檔案不是有效的 JSON", "The file is not valid JSON", "Файл не является корректным JSON");
            A("cv2_err_notsekai", "这不是 WebSekai 的 .sekai 工程文件", "這不是 WebSekai 的 .sekai 工程檔案", "Not a WebSekai .sekai project", "Это не проект .sekai от WebSekai");
            A("cv2_err_sekversion", "工程版本 {0} 暂不支持", "工程版本 {0} 暫不支援", "Project version {0} is not supported", "Версия проекта {0} не поддерживается");
            A("cv2_err_noproject", "工程里缺少谱面数据", "工程裡缺少譜面資料", "The project has no chart data", "В проекте нет данных нот");
            A("cv2_err_uscversion", "USC 版本 {0} 暂不支持", "USC 版本 {0} 暫不支援", "USC version {0} is not supported", "Версия USC {0} не поддерживается");
            A("cv2_err_badusc", "USC 文件缺少 objects 数组", "USC 檔案缺少 objects 陣列", "The USC file has no objects array", "В файле USC нет массива objects");
            A("cv2_err_badslide", "USC 长条至少要起点和终点两个节点", "USC 長條至少要起點和終點兩個節點", "A USC slide needs at least two knots", "Слайд USC должен иметь минимум две точки");
            A("cv2_err_badguide", "USC 装饰长条至少要两个节点", "USC 裝飾長條至少要兩個節點", "A USC guide needs at least two knots", "Гид USC должен иметь минимум две точки");
            A("cv2_err_nobpm", "USC 谱面里没有 BPM", "USC 譜面裡沒有 BPM", "The USC chart has no BPM", "В USC нет BPM");
            A("cv2_w_sig", "拍号变化无法写进 USC，已忽略", "拍號變化無法寫進 USC，已忽略", "Time signature changes cannot be written to USC — ignored", "Смена размера не записывается в USC — пропущена");
            A("cv2_w_vol", "音效音量事件无法写进 USC，已忽略", "音效音量事件無法寫進 USC，已忽略", "Volume events cannot be written to USC — ignored", "События громкости не пишутся в USC — пропущены");
            A("cv2_w_single", "音符 {0} 的类型 {1} 不能单独导出，已跳过", "音符 {0} 的類型 {1} 不能單獨匯出，已跳過", "Note {0} (type {1}) cannot be exported alone — skipped", "Нота {0} (тип {1}) не экспортируется отдельно — пропущена");
            A("cv2_w_slide", "长条节点 {0} 的类型 {1} 不支持，已按普通节点处理", "長條節點 {0} 的類型 {1} 不支援，已按普通節點處理", "Slide knot {0} (type {1}) is unsupported — treated as plain", "Узел слайда {0} (тип {1}) не поддерживается");
            A("cv2_w_verify", "校验：该格式无法精确表示 {0}/{1} 个音符的细节，已尽量保留（不影响游玩）", "校驗：該格式無法精確表示 {0}/{1} 個音符的細節，已盡量保留（不影響遊玩）", "Check: {0}/{1} notes could not be represented exactly in this format (best effort kept)", "Проверка: {0} из {1} нот нельзя передать точно в этом формате");
            A("cv2_w_damage", "伤害音符（Damage）本家不支持，已跳过", "傷害音符（Damage）本家不支援，已跳過", "Damage notes are not supported by PJSK — skipped", "Ноты Damage не поддерживаются — пропущены");
            A("cv2_w_unknown", "忽略了未知的 USC 对象（{0}）", "忽略了未知的 USC 物件（{0}）", "Ignored unknown USC object ({0})", "Пропущен неизвестный объект USC ({0})");
            A("cv2_w_skipnote", "忽略了谱面开始前或假音符", "忽略了譜面開始前或假音符", "Ignored fake or negative-time notes", "Пропущены фейковые/отрицательные ноты");
            A("cv2_w_fakeseg", "忽略了一段本家不支持的假长条/伤害长条", "忽略了一段本家不支援的假長條/傷害長條", "Ignored an unsupported fake/damage slide segment", "Пропущен неподдерживаемый сегмент слайда");
            A("cv2_w_outlane", "有音符超出 12 轨范围，已移回轨道内", "有音符超出 12 軌範圍，已移回軌道內", "Some notes were outside the 12 lanes — moved back inside", "Часть нот вне 12 дорожек — сдвинуты внутрь");
            A("cv2_w_sigat", "拍号变化不在小节开头，已按小节开头处理", "拍號變化不在小節開頭，已按小節開頭處理", "A time signature change was not at a bar start — snapped", "Смена размера не в начале такта — выровнена");
            A("cv2_w_bars", "谱面超过 SUS 的 1000 小节范围，后面的没有导出", "譜面超過 SUS 的 1000 小節範圍，後面的沒有匯出", "Chart exceeds the 1000-bar SUS limit — the rest was not written", "Ноты превышают лимит 1000 тактов SUS");
            A("cv2_w_toomany", "同一个小节里的同类音符过多，有一部分没写进 SUS", "同一個小節裡的同類音符過多，有一部分沒寫進 SUS", "Too many same-kind notes in one bar — some were not written", "Слишком много нот одного типа в такте");
            A("cv2_w_bpm", "BPM 种类过多，超出的没有导出", "BPM 種類過多，超出的沒有匯出", "Too many distinct BPM values", "Слишком много значений BPM");
            A("cv2_w_sustype", "音符 {0} 的类型 {1} 写不进 SUS，已跳过", "音符 {0} 的類型 {1} 寫不進 SUS，已跳過", "Note {0} (type {1}) cannot be written to SUS — skipped", "Нота {0} (тип {1}) не пишется в SUS — пропущена");
            A("cv2_w_flickdir", "滑键带有缓动属性，SUS 不支持，已按滑键导出", "滑鍵帶有緩動屬性，SUS 不支援，已按滑鍵匯出", "A flick with easing — SUS cannot store both; exported as flick", "Флик с изингом — SUS не хранит оба");
            A("cv2_w_skip", "独立音符带有跳过属性，已忽略该属性", "獨立音符帶有跳過屬性，已忽略該屬性", "A single note had a skip flag — ignored", "Одиночная нота имела флаг skip — проигнорирован");
            A("cv2_w_streams", "同时存在的长条超过 36 条，多出的没写进 SUS", "同時存在的長條超過 36 條，多出的沒寫進 SUS", "More than 36 concurrent slides — the rest was not written", "Больше 36 одновременных слайдов");
            A("cv2_w_quote", "标题/作曲者里有引号或换行，已替换", "標題/作曲者裡有引號或換行，已替換", "Quotes or newlines in title/artist were replaced", "Кавычки/переводы строк заменены");
        }

        public static string T(string key, params object[] args)
        {
            if (!Table.TryGetValue(key, out var arr)) return key;
            int i = Lang switch { ZhHant => 1, En => 2, Ru => 3, _ => 0 };
            string s = arr[i];
            try { return args == null || args.Length == 0 ? s : string.Format(s, args); }
            catch { return s; }
        }

        public static string LangDisplay(string code) => code switch
        {
            ZhHant => T("lang_tw"),
            En => T("lang_en"),
            Ru => T("lang_ru"),
            _ => T("lang_zh")
        };

        public static readonly string[] AllLangs = { ZhHans, ZhHant, En, Ru };
    }
}












