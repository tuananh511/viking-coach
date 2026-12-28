# Build tự động và phát hành

**Không push DLL lên git.** Repo chỉ chứa mã nguồn, `.gitignore` đã chặn `*.dll`. GitHub Actions build DLL theo `.github/workflows/build.yml`.

## Action làm gì

| Khi nào | Kết quả |
|---|---|
| Push lên `main` hoặc mở pull request | Chạy test, build DLL, chạy thử với Unity giả lập. DLL nằm ở mục **Artifacts** cuối trang của lần chạy |
| Đẩy tag `v*` | Như trên, rồi tạo trang **Releases** kèm `VikingCoach.dll` và `VikingCoach-manual.zip` (đóng gói bằng `tools/package.sh`) |

Artifacts cần đăng nhập GitHub để tải và mặc định tự xóa sau 90 ngày, chỉ để thử. Người chơi tải ở Releases.

## Phát hành một phiên bản

1. Sửa số phiên bản ở **hai chỗ**, phải giống nhau: `Plugin.Version` trong `src/Plugin/Plugin.cs` và `<Version>` trong `src/Plugin/VikingCoach.csproj`.
2. Trong `CHANGELOG.md`, đổi mục "Chưa phát hành" thành số phiên bản và ngày. Cập nhật `PROGRESS.md`.
3. Push lên `main`, đợi Action xanh.
4. Tải DLL từ Artifacts, thử trong game theo [TESTING_INGAME.md](TESTING_INGAME.md).
5. Đẩy tag, thay `X.Y.Z` bằng số phiên bản:

   ```sh
   git tag vX.Y.Z
   git push origin vX.Y.Z
   ```

6. Mở Releases kiểm tra có file DLL và file zip. Nếu chưa thử kỹ trong game, bấm **Edit** và tích **Set as a pre-release**.

## Khi Action báo đỏ

- Mở lần chạy, bấm vào bước có dấu đỏ để xem log, rồi chạy lại đúng lệnh đó trên máy.
- Máy của GitHub có thể dùng .NET SDK mới hơn máy bạn. Phiên bản C# được ghim trong `Directory.Build.props` để tránh khác biệt; đừng đổi lại thành `latest`.
- Lỡ đẩy tag mà build hỏng: sửa lỗi, push lên `main`, rồi xóa tag và tạo lại. Chỉ làm vậy khi release chưa được tạo.

  ```sh
  git push origin --delete vX.Y.Z
  git tag -d vX.Y.Z
  ```
