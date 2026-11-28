import AppKit
import UniformTypeIdentifiers

final class Manager: NSObject, NSTableViewDataSource, NSTableViewDelegate, NSWindowDelegate {
  unowned let boot: Launcher
  let window = NSWindow(
    contentRect: NSRect(x: 0, y: 0, width: 760, height: 398),
    styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
  let table = NSTableView()
  let title = NSTextField(labelWithString: "")
  let detail = NSStackView()
  var ids: [String] = []
  var current: String?
  var draft = ""
  var prefs: UserDefaults { boot.preferences }
  init(_ boot: Launcher) {
    self.boot = boot
    super.init()
  }
  func name(_ id: String) -> String {
    URL(fileURLWithPath: boot.paths[id] ?? id).deletingPathExtension().lastPathComponent
  }
  func path(_ id: String) -> URL? {
    if let p = boot.paths[id] {
      let u = URL(fileURLWithPath: p)
      if boot.validApp(u), Bundle(url: u)?.bundleIdentifier == id { return u }
    }
    return boot.workspace.urlForApplication(withBundleIdentifier: id).flatMap {
      boot.validApp($0) ? $0 : nil
    }
  }
  func show() {
    var paths = boot.paths
    let removed = prefs.stringArray(forKey: "removed") ?? []
    for id in [
      "com.anthropic.claudefordesktop", "com.openai.codex", "com.openai.chat",
      "com.google.GeminiMacOS", "com.google.antigravity", "com.deepseek.dsh",
    ] where !removed.contains(id) && paths[id] == nil {
      paths[id] = boot.workspace.urlForApplication(withBundleIdentifier: id)?.path
    }
    prefs.set(paths, forKey: "apps")
    window.title = "开场秀 · App Opening"
    window.delegate = self
    let sidebar = NSStackView()
    sidebar.orientation = .vertical
    sidebar.alignment = .leading
    table.addTableColumn(NSTableColumn(identifier: .init("app")))
    table.headerView = nil
    table.rowHeight = 44
    table.dataSource = self
    table.delegate = self
    let scroll = NSScrollView()
    scroll.documentView = table
    scroll.hasVerticalScroller = true
    sidebar.addArrangedSubview(scroll)
    let add = NSButton(title: "添加 App…", target: self, action: #selector(addApp))
    let remove = NSButton(title: "移除配置", target: self, action: #selector(removeApp))
    sidebar.addArrangedSubview(NSStackView(views: [add, remove]))
    detail.orientation = .vertical
    detail.alignment = .leading
    detail.spacing = 14
    title.font = .systemFont(ofSize: 22, weight: .semibold)
    let preview = NSButton(title: "预览动画", target: boot, action: #selector(Launcher.previewMovie))
    boot.movieMenu.target = self
    boot.movieMenu.action = #selector(changeMovie)
    let save = NSButton(title: "保存", target: self, action: #selector(saveAction))
    let launch = NSButton(title: "启动", target: self, action: #selector(launchAction))
    launch.keyEquivalent = "\r"
    let creator = CreatorButton(
      title: "波子哥 开源", target: boot, action: #selector(Launcher.showCreator))
    creator.isBordered = false
    for v in [
      title, NSTextField(labelWithString: "启动动画"), NSStackView(views: [boot.movieMenu, preview]),
      boot.originalLaunch, NSStackView(views: [save, launch]), creator,
    ] { detail.addArrangedSubview(v) }
    let root = NSStackView(views: [sidebar, NSBox(), detail])
    root.alignment = .top
    root.spacing = 20
    let divider = root.arrangedSubviews[1] as! NSBox
    divider.boxType = .separator
    let host = window.contentView!
    host.addSubview(root)
    root.translatesAutoresizingMaskIntoConstraints = false
    NSLayoutConstraint.activate([
      root.leadingAnchor.constraint(equalTo: host.leadingAnchor, constant: 20),
      root.trailingAnchor.constraint(equalTo: host.trailingAnchor, constant: -20),
      root.topAnchor.constraint(equalTo: host.topAnchor, constant: 22),
      scroll.heightAnchor.constraint(equalToConstant: 294),
      scroll.widthAnchor.constraint(equalToConstant: 245),
      divider.heightAnchor.constraint(equalToConstant: 326),
      boot.movieMenu.widthAnchor.constraint(equalToConstant: 228),
      creator.widthAnchor.constraint(equalToConstant: 310),
      creator.heightAnchor.constraint(equalToConstant: 54),
    ])
    window.center()
    window.makeKeyAndOrderFront(nil)
    if !prefs.bool(forKey: "migrationChecked") {
      let old =
        UserDefaults.standard.persistentDomain(forName: "io.github.bozi.antigravity-boot") ?? [:]
      let applicable = paths.keys.filter { old["movie." + $0] is String }
      if !applicable.isEmpty {
        let a = NSAlert()
        a.messageText = "导入 Antigravity Boot 的动画选择？"
        a.addButton(withTitle: "导入")
        a.addButton(withTitle: "跳过")
        if a.runModal() == .alertFirstButtonReturn {
          for id in applicable { prefs.set(old["movie." + id], forKey: "movie." + id) }
        }
      }
      prefs.set(true, forKey: "migrationChecked")
    }
    reload(prefs.string(forKey: "selected"))
  }
  func reload(_ select: String?) {
    current = nil
    ids = boot.paths.keys.sorted {
      name($0).localizedStandardCompare(name($1)) == .orderedAscending
    }
    table.reloadData()
    if !ids.isEmpty {
      let i = select.flatMap { ids.firstIndex(of: $0) } ?? 0
      table.selectRowIndexes(IndexSet(integer: i), byExtendingSelection: false)
      load(ids[i])
    } else {
      detail.isHidden = true
    }
  }
  func numberOfRows(in tableView: NSTableView) -> Int { ids.count }
  func tableView(_ tableView: NSTableView, viewFor tableColumn: NSTableColumn?, row: Int) -> NSView?
  {
    let id = ids[row]
    let icon = NSImageView()
    icon.image = boot.workspace.icon(forFile: boot.paths[id]!)
    icon.widthAnchor.constraint(equalToConstant: 30).isActive = true
    let status = NSTextField(
      labelWithString: prefs.bool(forKey: "original." + id) ? "监听已开启" : "手动启动")
    status.font = .systemFont(ofSize: 10)
    status.textColor = .secondaryLabelColor
    let labels = NSStackView(views: [NSTextField(labelWithString: name(id)), status])
    labels.orientation = .vertical
    labels.spacing = 1
    labels.alignment = .leading
    return NSStackView(views: [icon, labels])
  }
  func tableView(_ tableView: NSTableView, shouldSelectRow row: Int) -> Bool {
    current == ids[row] || allowDiscard()
  }
  func tableViewSelectionDidChange(_ notification: Notification) {
    if ids.indices.contains(table.selectedRow) { load(ids[table.selectedRow]) }
  }
  func load(_ id: String) {
    current = id
    prefs.set(id, forKey: "selected")
    detail.isHidden = false
    title.stringValue = name(id)
    boot.originalLaunch.state = prefs.bool(forKey: "original." + id) ? .on : .off
    draft = boot.movieSelection(for: id)
    menus()
  }
  func menus() {
    var items = boot.builtInMovies
    if draft.hasPrefix("/") { items.append((URL(fileURLWithPath: draft).lastPathComponent, draft)) }
    items.append(("选择本地 MP4…", "browse"))
    boot.movieMenu.removeAllItems()
    for (name, value) in items {
      boot.movieMenu.addItem(withTitle: name)
      boot.movieMenu.lastItem?.representedObject = value
    }
    boot.movieMenu.selectItem(at: items.firstIndex { $0.1 == draft } ?? 0)
  }
  @objc func changeMovie() {
    guard let choice = boot.movieMenu.selectedItem?.representedObject as? String else { return }
    if choice == "browse" {
      if let url = boot.pickMovie() { draft = url.path }
      menus()
    } else {
      draft = choice
    }
  }
  func save() -> Bool {
    guard let id = current else { return true }
    guard let url = path(id) else {
      boot.message("应用已移动或删除，请重新选择应用。")
      return false
    }
    guard let movie = boot.movieURL(draft), FileManager.default.isReadableFile(atPath: movie.path)
    else {
      boot.message("视频文件已移动，请重新选择。")
      return false
    }
    let enabled = boot.originalLaunch.state == .on
    if enabled && !prefs.bool(forKey: "original." + id)
      && UserDefaults.standard.persistentDomain(forName: "io.github.bozi.antigravity-boot")?[
        "original." + id] as? Bool == true
    {
      boot.message("请先在 Antigravity Boot 中关闭此应用的监听，避免重复播放。")
      return false
    }
    do { try boot.saveOriginalLaunch(enabled, for: id) } catch {
      boot.message(error.localizedDescription)
      return false
    }
    var paths = boot.paths
    paths[id] = url.path
    prefs.set(paths, forKey: "apps")
    prefs.set(draft, forKey: "movie." + id)
    if let i = ids.firstIndex(of: id) {
      table.reloadData(forRowIndexes: IndexSet(integer: i), columnIndexes: IndexSet(integer: 0))
    }
    return true
  }
  func allowDiscard() -> Bool {
    guard let id = current,
      draft != boot.movieSelection(for: id)
        || (boot.originalLaunch.state == .on) != prefs.bool(forKey: "original." + id)
    else { return true }
    let a = NSAlert()
    a.messageText = "保存当前应用的修改？"
    for t in ["保存", "放弃", "继续编辑"] { a.addButton(withTitle: t) }
    switch a.runModal() {
    case .alertFirstButtonReturn: return save()
    case .alertSecondButtonReturn: return true
    default: return false
    }
  }
  @objc func saveAction() { _ = save() }
  @objc func launchAction() {
    guard save(), let id = current, let u = path(id) else { return }
    window.orderOut(nil)
    boot.start(u)
  }
  @objc func addApp() {
    let panel = NSOpenPanel()
    panel.allowedContentTypes = [.applicationBundle]
    guard panel.runModal() == .OK, let u = panel.url else { return }
    guard boot.validApp(u), let id = Bundle(url: u)?.bundleIdentifier else {
      boot.message("请选择其他可运行的 App。")
      return
    }
    guard allowDiscard() else { return }
    var paths = boot.paths
    paths[id] = u.path
    prefs.set(paths, forKey: "apps")
    reload(id)
  }
  @objc func removeApp() {
    guard let id = current else { return }
    do { try boot.saveOriginalLaunch(false, for: id) } catch {
      boot.message(error.localizedDescription)
      return
    }
    var paths = boot.paths
    paths.removeValue(forKey: id)
    prefs.set(paths, forKey: "apps")
    prefs.set(Array(Set((prefs.stringArray(forKey: "removed") ?? []) + [id])), forKey: "removed")
    prefs.removeObject(forKey: "movie." + id)
    reload(nil)
  }
  func windowShouldClose(_ sender: NSWindow) -> Bool { allowDiscard() }
  func windowWillClose(_ notification: Notification) { NSApp.terminate(nil) }
}
