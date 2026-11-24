# Chuẩn Viết Commit (Commit Convention Guide)

Tài liệu này tổng hợp các chuẩn viết commit phổ biến trong ngành phát triển phần mềm và hướng dẫn chi tiết chuẩn **Conventional Commits** đã được tích hợp tự động vào dự án này.

---

## 1. Tổng quan các chuẩn viết commit phổ biến trên thế giới

### 1.1 Conventional Commits (Chuẩn phổ biến & chuẩn công nghiệp)
- **Nguồn gốc**: Bắt nguồn từ chuẩn commit của AngularJS, kết hợp với chuẩn đánh phiên bản ngữ nghĩa (Semantic Versioning - SemVer).
- **Mục tiêu**: Tạo lịch sử commit rõ ràng, cho phép tạo tự động CHANGELOG, tính toán phiên bản release tự động (Automated Semantic Release).
- **Cấu trúc**: `<type>(<scope>): <subject>`

### 1.2 Gitmoji (Chuẩn trực quan kết hợp Emoji)
- **Nguồn gốc**: Dự án mã nguồn mở Gitmoji ([gitmoji.dev](https://gitmoji.dev/)).
- **Mục tiêu**: Dùng icon emoji mở đầu commit giúp duyệt lịch sử trực quan, sinh động.
- **Ví dụ**:
  - `:sparkles:` ✨ : Tính năng mới (`feat`)
  - `:bug:` 🐛 : Sửa lỗi (`fix`)
  - `:memo:` 📝 : Cập nhật tài liệu (`docs`)
  - `:recycle:` ♻️ : Tái cấu trúc code (`refactor`)
  - `:zap:` ⚡ : Cải thiện hiệu năng (`perf`)
  - `:art:` 🎨 : Cải thiện format, cấu trúc giao diện (`style`)

### 1.3 Quy tắc vàng 50/72 (Git Rule of 50/72)
- Dòng tiêu đề (Subject) dài **tối đa 50 ký tự** (không vượt quá 72 ký tự).
- Để trống một dòng giữa Subject và Body.
- Phần thân (Body) bẻ dòng (hard-wrap) ở **tối đa 72 ký tự** để hiển thị chuẩn trên terminal và các công cụ Git log.
- Viết ở **thể mệnh lệnh hiện tại (Imperative mood)**: "Add feature" thay vì "Added feature" hay "Adds feature".
- Không kết thúc Subject bằng dấu chấm.

---

## 2. Chuẩn áp dụng cho dự án: Conventional Commits v1.0.0

### 2.1 Cấu trúc chuẩn của một commit

```
<type>[optional scope]: <description>

[optional body]

[optional footer(s)]
```

### 2.2 Bảng tra cứu các `<type>` chuẩn

| Type | Ý nghĩa | SemVer | Ví dụ trong Game Dev |
| :--- | :--- | :--- | :--- |
| **`feat`** | Thêm tính năng, cơ chế hoặc nội dung mới | MINOR | `feat(player): add double jump ability` |
| **`fix`** | Sửa lỗi, bug phát sinh | PATCH | `fix(ui): prevent inventory window clipping off-screen` |
| **`docs`** | Thêm hoặc sửa tài liệu, README, ghi chú | PATCH | `docs: add game design document for boss fight` |
| **`style`** | Format code, khoảng trắng, dấu phẩy (không đổi logic) | PATCH | `style(audio): format AudioManager class according to C# rules` |
| **`refactor`** | Tái cấu trúc code (không thêm tính năng, không sửa lỗi) | PATCH | `refactor(combat): extract damage calculation into separate strategy` |
| **`perf`** | Tối ưu hóa hiệu năng, giảm lag, tối ưu bộ nhớ | PATCH | `perf(render): optimize draw calls in dungeon scene` |
| **`test`** | Thêm, sửa unit test, integration test | PATCH | `test(inventory): add tests for stackable item limits` |
| **`build`** | Thay đổi hệ thống build, packages, thư viện bên thứ 3 | PATCH | `build(deps): update Addressables package to 1.21.0` |
| **`ci`** | Cấu hình CI/CD (GitHub Actions, build bot, test runner) | PATCH | `ci: add automated build workflow for windows standalone` |
| **`chore`** | Các công việc bảo trì lặt vặt (gitignore, config tool,...) | PATCH | `chore: update gitignore for temp folders` |
| **`revert`** | Hoàn tác lại một commit trước đó | Tùy ngữ cảnh | `revert: revert "feat(player): add dash ability"` |

---

### 2.3 Thành phần chi tiết

#### Scope (Phạm vi - tùy chọn)
Scope giúp xác định ngay module hoặc hệ thống bị ảnh hưởng. Trong Game Dev, các scope thường dùng:
- `player`, `enemy`, `combat`, `ai`
- `ui`, `hud`, `menu`, `inventory`
- `audio`, `vfx`, `animation`
- `save-load`, `network`, `physics`
- `level-design`, `scenes`, `quest`

#### Subject (Tiêu đề ngắn)
- Viết ngắn gọn, súc tích (khuyến nghị dưới 50 ký tự, tối đa 72 ký tự).
- Dùng thể mệnh lệnh: `add`, `fix`, `remove`, `update`, `optimize`, `implement`.
- Không viết hoa chữ cái đầu và **không có dấu chấm** ở cuối câu.

#### Body (Nội dung chi tiết - tùy chọn)
- Giải thích **tại sao** cần thay đổi và thay đổi **như thế nào** (ngắn gọn).
- Bẻ dòng ở 72 ký tự.
- Ví dụ:
  ```
  fix(combat): fix infinite combo attack loop
  
  Previously, the attack animation state did not reset if the player was
  hit mid-combo, allowing endless attacks. Now, an OnHit interrupt event
  is listened to, resetting the combo counter immediately.
  ```

#### Footer (Breaking changes & Ticket references - tùy chọn)
- **Breaking Change**: Thay đổi lớn làm mất tương thích ngược (tương ứng MAJOR trong SemVer).
  - Có thể thêm dấu `!` sau type: `feat(api)!: redesign save file schema`
  - Hoặc khai báo ở Footer:
    ```
    BREAKING CHANGE: Save files prior to version 2.0 are no longer compatible.
    ```
- **Ticket / Issue**: Liên kết với task quản lý (GitHub Issue, Jira, Trello,...):
  ```
  Closes #42
  Fixes #108
  Refs #204
  ```

---

## 3. Cấu hình tự động đã được tích hợp trong dự án

Dự án này đã được thiết lập sẵn 2 công cụ cốt lõi:

### 3.1 Git Commit Template (`.gitmessage`)
Khi bạn gõ lệnh `git commit` (không kèm cờ `-m`), Git sẽ tự động mở file mẫu hướng dẫn trực tiếp trong editor của bạn:
- Nhắc nhở cấu trúc `<type>(<scope>): <subject>`
- Hiển thị danh sách các `type` hợp lệ để tra cứu nhanh.

### 3.2 Git Hook Kiểm Tra Tự Động (`.githooks/commit-msg`)
Một Git hook độc lập đã được kích hoạt. Mỗi khi bạn thực hiện commit:
- Hook sẽ kiểm tra xem commit message có tuân thủ cấu trúc Conventional Commits hay không.
- Nếu **sai chuẩn**, Git sẽ từ chối commit và in ra thông báo lỗi kèm hướng dẫn định dạng đúng.
- Nếu **đúng chuẩn**, commit sẽ được tạo bình thường.

---

## 4. Hướng dẫn thiết lập khi clone dự án sang máy mới

Vì thư mục `.git` không được push lên remote repo, khi bạn hoặc đồng đội clone repo này về máy mới, chỉ cần chạy 2 lệnh sau:

```bash
# 1. Kích hoạt thư mục Git hooks của dự án
git config core.hooksPath .githooks

# 2. Kích hoạt Git commit template
git config commit.template .gitmessage
```

---

## 5. Công cụ và Extensions hỗ trợ

Nếu bạn sử dụng các IDE/Code Editor phổ biến, bạn có thể cài các extension sau để sinh commit message chuẩn chỉ với 1 cú click:

- **VS Code**: Cài extension `Conventional Commits` (của Vivaxy). Nhấn `Ctrl+Shift+P` -> gõ `Conventional Commit` để được hỏi lần lượt type, scope, subject.
- **JetBrains Rider / IDEA**: Cài plugin `Git Commit Template` hoặc `Conventional Commit`.
- **Git CLI**: Có thể sử dụng công cụ `Commitizen` (`npx git-cz` hoặc `cz-cli`).
