#!/bin/sh
# Đóng gói bản chép tay: giải nén thẳng vào thư mục game là DLL vào đúng chỗ.
# Chạy từ gốc repo sau khi build. Kết quả: dist/VikingCoach.dll và dist/VikingCoach-manual.zip
set -e
root=$(pwd)
pack=$(mktemp -d)
mkdir -p dist "$pack/BepInEx/plugins"
cp src/Plugin/bin/Release/netstandard2.1/VikingCoach.dll dist/
cp dist/VikingCoach.dll "$pack/BepInEx/plugins/"
cp docs/INSTALL.md "$pack/VikingCoach-huong-dan.txt"
cp LICENSE "$pack/VikingCoach-LICENSE.txt"
cat src/Plugin/Fonts/OFL-*.txt > "$pack/VikingCoach-font-licenses.txt"
# -FS: đồng bộ zip cũ với nội dung mới nếu đã có sẵn.
cd "$pack" && zip -qrFS "$root/dist/VikingCoach-manual.zip" .
