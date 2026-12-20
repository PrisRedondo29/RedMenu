using System;
using System.Collections.Generic;
using UnityEngine;

namespace RedMenu.Localization;

internal static class Strings
{
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = new(StringComparer.OrdinalIgnoreCase)
    {
        ["EN"] = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["title"] = "RedMenu",
            ["mods_header"] = "Installed Mods",
            ["search_placeholder"] = "Search mods...",
            ["open_mods_folder"] = "Mods Folder",
            ["close"] = "Close",
            ["apply"] = "Apply",
            ["discard"] = "Discard",
            ["reset"] = "Reset",
            ["reset_all"] = "Reset Mod",
            ["pending_changes_one"] = "1 unsaved change",
            ["pending_changes_many"] = "{0} unsaved changes",
            ["no_pending_changes"] = "No pending changes",
            ["select_mod_hint"] = "Select a mod on the left to view and edit its configuration.",
            ["no_mods_found"] = "No mods matched your search.",
            ["no_config"] = "This mod has no editable .cfg settings.",
            ["no_config_hint"] = "Mod authors or users can add a description and read-only controls via RedMenuAPI or a *.redmenu.json file next to the mod.",
            ["mod_author"] = "Author",
            ["controls_header"] = "Controls & Shortcuts",
            ["mod_guid"] = "GUID",
            ["mod_version"] = "Version",
            ["mod_config_path"] = "Config",
            ["mod_source_live"] = "Live BepInEx Config",
            ["mod_source_file"] = "Disk .cfg File",
            ["mod_source_api"] = "RedMenu API",
            ["mod_source_none"] = "No Config",
            ["badge_cfg"] = "CFG",
            ["badge_disabled"] = "DISABLED",
            ["badge_restart"] = "Restart required",
            ["mod_enabled"] = "Enabled",
            ["mod_disabled"] = "Disabled",
            ["mod_toggle_will_enable"] = "Will enable on restart",
            ["mod_toggle_will_disable"] = "Will disable on restart",
            ["actions_header"] = "Actions",
            ["action_run_toast"] = "Executed: {0}",
            ["keybind_press"] = "Press any key... (Esc)",
            ["confirm_title"] = "Apply Configuration Changes",
            ["confirm_warning"] = "Applying and restarting will close Red Life immediately.\nAny unsaved game progress will be lost!",
            ["confirm_summary_header"] = "Modified mods ({0}):",
            ["confirm_apply_restart"] = "Apply & Restart",
            ["confirm_save_only"] = "Save Only (No Restart)",
            ["confirm_cancel"] = "Cancel",
            ["saved_toast"] = "Changes saved to .cfg files.",
            ["restarting_toast"] = "Changes saved. Restarting Red Life...",
            ["invalid_number"] = "Invalid value",
            ["hotkey_hint"] = "Press {0} or Esc to close"
        },
        ["ES"] = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["title"] = "RedMenu",
            ["mods_header"] = "Mods Instalados",
            ["search_placeholder"] = "Buscar mods...",
            ["open_mods_folder"] = "Carpeta de Mods",
            ["close"] = "Cerrar",
            ["apply"] = "Aplicar",
            ["discard"] = "Descartar",
            ["reset"] = "Restaurar",
            ["reset_all"] = "Restaurar Mod",
            ["pending_changes_one"] = "1 cambio sin aplicar",
            ["pending_changes_many"] = "{0} cambios sin aplicar",
            ["no_pending_changes"] = "Sin cambios pendientes",
            ["select_mod_hint"] = "Seleccioná un mod a la izquierda para ver y editar su configuración.",
            ["no_mods_found"] = "No se encontraron mods con ese filtro.",
            ["no_config"] = "Este mod no tiene ajustes .cfg editables.",
            ["no_config_hint"] = "Los modders o usuarios pueden agregar descripción y atajos informativos con RedMenuAPI o un archivo *.redmenu.json junto al mod.",
            ["mod_author"] = "Autor",
            ["controls_header"] = "Controles y Atajos",
            ["mod_guid"] = "GUID",
            ["mod_version"] = "Versión",
            ["mod_config_path"] = "Archivo",
            ["mod_source_live"] = "Config BepInEx en vivo",
            ["mod_source_file"] = "Archivo .cfg en disco",
            ["mod_source_api"] = "API de RedMenu",
            ["mod_source_none"] = "Sin configuración",
            ["badge_cfg"] = "CFG",
            ["badge_disabled"] = "DESACTIVADO",
            ["badge_restart"] = "Requiere reinicio",
            ["mod_enabled"] = "Activo",
            ["mod_disabled"] = "Desactivado",
            ["mod_toggle_will_enable"] = "Se activará al reiniciar",
            ["mod_toggle_will_disable"] = "Se desactivará al reiniciar",
            ["actions_header"] = "Acciones",
            ["action_run_toast"] = "Ejecutado: {0}",
            ["keybind_press"] = "Presioná una tecla... (Esc)",
            ["confirm_title"] = "Aplicar cambios de configuración",
            ["confirm_warning"] = "Aplicar y reiniciar cerrará Red Life de inmediato.\n¡Cualquier progreso no guardado se perderá!",
            ["confirm_summary_header"] = "Mods modificados ({0}):",
            ["confirm_apply_restart"] = "Aplicar y Reiniciar",
            ["confirm_save_only"] = "Solo Guardar",
            ["confirm_cancel"] = "Cancelar",
            ["saved_toast"] = "Cambios guardados en los archivos .cfg.",
            ["restarting_toast"] = "Cambios guardados. Reiniciando Red Life...",
            ["invalid_number"] = "Valor inválido",
            ["hotkey_hint"] = "Presioná {0} o Esc para cerrar"
        },
        ["RU"] = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["title"] = "RedMenu",
            ["mods_header"] = "Установленные моды",
            ["search_placeholder"] = "Поиск модов...",
            ["open_mods_folder"] = "Папка модов",
            ["close"] = "Закрыть",
            ["apply"] = "Применить",
            ["discard"] = "Отменить",
            ["reset"] = "Сброс",
            ["reset_all"] = "Сбросить мод",
            ["pending_changes_one"] = "1 несохранённое изменение",
            ["pending_changes_many"] = "Несохранённых изменений: {0}",
            ["no_pending_changes"] = "Нет изменений",
            ["select_mod_hint"] = "Выберите мод слева, чтобы просмотреть и изменить его настройки.",
            ["no_mods_found"] = "Моды по вашему запросу не найдены.",
            ["no_config"] = "У этого мода нет редактируемых настроек .cfg.",
            ["no_config_hint"] = "Авторы модов или пользователи могут добавить описание и горячие клавиши через RedMenuAPI или файл *.redmenu.json рядом с модом.",
            ["mod_author"] = "Автор",
            ["controls_header"] = "Управление и клавиши",
            ["mod_guid"] = "GUID",
            ["mod_version"] = "Версия",
            ["mod_config_path"] = "Файл",
            ["mod_source_live"] = "Конфиг BepInEx",
            ["mod_source_file"] = "Файл .cfg на диске",
            ["mod_source_api"] = "RedMenu API",
            ["mod_source_none"] = "Нет конфига",
            ["badge_cfg"] = "CFG",
            ["badge_disabled"] = "ОТКЛЮЧЁН",
            ["badge_restart"] = "Нужен перезапуск",
            ["mod_enabled"] = "Включён",
            ["mod_disabled"] = "Отключён",
            ["mod_toggle_will_enable"] = "Включится после перезапуска",
            ["mod_toggle_will_disable"] = "Отключится после перезапуска",
            ["actions_header"] = "Действия",
            ["action_run_toast"] = "Выполнено: {0}",
            ["keybind_press"] = "Нажмите клавишу... (Esc)",
            ["confirm_title"] = "Применить изменения",
            ["confirm_warning"] = "Применение с перезапуском немедленно закроет Red Life.\nВесь несохранённый прогресс будет потерян!",
            ["confirm_summary_header"] = "Изменённые моды ({0}):",
            ["confirm_apply_restart"] = "Применить и перезапустить",
            ["confirm_save_only"] = "Только сохранить",
            ["confirm_cancel"] = "Отмена",
            ["saved_toast"] = "Изменения сохранены в файлы .cfg.",
            ["restarting_toast"] = "Изменения сохранены. Перезапуск Red Life...",
            ["invalid_number"] = "Неверное значение",
            ["hotkey_hint"] = "Нажмите {0} или Esc, чтобы закрыть"
        }
    };

    internal static string DetectedGameLanguage { get; set; }

    public static string CurrentLanguage
    {
        get
        {
            var lang = Plugin.UiLanguage?.Value;
            if (!string.IsNullOrWhiteSpace(lang) &&
                !string.Equals(lang, "AUTO", StringComparison.OrdinalIgnoreCase) &&
                Tables.ContainsKey(lang))
            {
                return lang.ToUpperInvariant();
            }

            if (!string.IsNullOrWhiteSpace(DetectedGameLanguage) && Tables.ContainsKey(DetectedGameLanguage))
                return DetectedGameLanguage.ToUpperInvariant();

            return Application.systemLanguage switch
            {
                SystemLanguage.Spanish => "ES",
                SystemLanguage.Russian => "RU",
                _ => "EN"
            };
        }
        set
        {
            if (Plugin.UiLanguage == null || string.IsNullOrWhiteSpace(value))
                return;

            var normalized = value.Trim().ToUpperInvariant();
            if (string.Equals(normalized, "AUTO", StringComparison.OrdinalIgnoreCase) || Tables.ContainsKey(normalized))
            {
                Plugin.UiLanguage.Value = normalized;
                Plugin.UiLanguage.ConfigFile?.Save();
            }
        }
    }

    public static string Get(string key)
    {
        var lang = CurrentLanguage;
        if (Tables.TryGetValue(lang, out var table) && table.TryGetValue(key, out var val))
            return val;

        if (Tables["EN"].TryGetValue(key, out var fallback))
            return fallback;

        return key;
    }

    public static string Format(string key, params object[] args)
    {
        var template = Get(key);
        return args == null || args.Length == 0 ? template : string.Format(template, args);
    }
}
