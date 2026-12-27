import SwiftUI

/// The translation check boxes on both find screens: one row per language, in columns
/// that line up, with the quick choices on the left.
struct VersionChecks: View {
    let translations: [TranslationInfo]
    @Binding var checked: Set<String>
    let useReader: () -> Void
    let choose: (String) -> Void

    var body: some View {
        HStack(alignment: .top, spacing: 16) {
            VStack(alignment: .leading, spacing: 4) {
                Button("성경보기 버전들만 선택", action: useReader)
                    .help("성경보기에 열린 번역만 선택")
                HStack(spacing: 4) {
                    choice("A", "모든 번역", "all")
                    choice("K", "한글 성경", "korean")
                    choice("E", "영문 성경", "english")
                    choice("U", "선택 해제", "none")
                }
            }
            .controlSize(.small)
            .fixedSize()
            VStack(alignment: .leading, spacing: 6) {
                row("한글", translations.filter { !$0.isEnglish })
                row("영어", translations.filter(\.isEnglish))
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    private func row(_ title: String, _ items: [TranslationInfo]) -> some View {
        HStack(alignment: .top, spacing: 8) {
            Text(title)
                .font(.system(size: 11, weight: .semibold))
                .foregroundStyle(.secondary)
                .frame(width: 28, alignment: .leading)
            LazyVGrid(
                columns: [GridItem(.adaptive(minimum: 68, maximum: 68), spacing: 4, alignment: .leading)],
                alignment: .leading,
                spacing: 6
            ) {
                ForEach(items) { info in
                    Toggle(info.shortName, isOn: Binding(
                        get: { checked.contains(info.id.lowercased()) },
                        set: { on in
                            if on {
                                checked.insert(info.id.lowercased())
                            } else {
                                checked.remove(info.id.lowercased())
                            }
                        }
                    ))
                    .toggleStyle(.checkbox)
                    .controlSize(.small)
                    .lineLimit(1)
                }
            }
        }
    }

    private func choice(_ title: String, _ help: String, _ kind: String) -> some View {
        Button(title) { choose(kind) }
            .frame(width: 28)
            .help(help)
    }
}

/// Recent finds. The result on screen is always the newest one, so it is shown as chosen.
struct FindPicker: View {
    let labels: [String]
    let hasResult: Bool
    let pick: (Int) -> Void

    var body: some View {
        let current = hasResult && !labels.isEmpty ? 0 : -1
        HStack(spacing: 4) {
            Text("히스토리")
                .fixedSize()
            Picker("히스토리", selection: Binding(
                get: { current },
                set: { index in
                    if index != current, labels.indices.contains(index) { pick(index) }
                }
            )) {
                if current < 0 {
                    Text(" ").tag(-1)
                }
                ForEach(Array(labels.enumerated()), id: \.offset) { index, label in
                    Text(label).tag(index)
                }
            }
            .labelsHidden()
            .pickerStyle(.menu)
            // The menu draws narrower than this frame; keep it next to its label.
            .frame(width: 340, alignment: .leading)
            .disabled(labels.isEmpty)
        }
        .padding(.leading, 8)
    }
}
