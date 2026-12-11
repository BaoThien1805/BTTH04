# BTTH04 Quản lý học sinh theo kiến trúc 3 lớp

## Chạy bằng Visual Studio
1. Mở QLHocSinh.BTTH04.sln.
2. Đặt QLHocSinh.GUI làm Startup Project.
3. Máy cần .NET 8 SDK, Windows Desktop Runtime và SQL Server.
4. appsettings.json mặc định dùng localhost, Windows Authentication và database QLHOCSINH_BTTH02 của bài trước.
5. Nếu máy chưa có schema, mở database/QLHOCSINH.sql trong SSMS, chạy với encoding UTF-8. Khi dùng sqlcmd, thêm -f 65001.
6. Nhấn F5.

Đổi server/database trong src/QLHocSinh.GUI/appsettings.json.
Biến môi trường QLHOCSINH_CONNECTION_STRING được ưu tiên hơn cấu hình file.
TrustServerCertificate=True phục vụ SQL Server local trong bài thực hành. Máy triển khai có chứng chỉ hợp lệ dùng False.
Nếu giữ database tên QLHOCSINH đúng PDF, sửa ConnectionString và USE/CREATE trong script tương ứng trước khi chạy.

## Kiến trúc
- GUI gồm MainForm nhập/xuất và điều phối.
- BLL gồm BOHocSinh, BOLop kiểm tra nghiệp vụ và gọi interface DAO.
- DAL gồm DAOHocSinh, DAOLop dùng ADO.NET với SQL có tham số.
- DTO gồm HocSinhInfo, LopInfo truyền dữ liệu giữa các lớp.
- Checks kiểm tra nghiệp vụ độc lập và tích hợp SQL có lựa chọn.

Program.cs là composition root, khởi tạo DAO và BO rồi truyền BO vào MainForm.
DTO là hợp đồng dùng chung, ba lớp xử lý là GUI, BLL, DAL.

## Sử dụng
- Chọn lớp tại “Lọc theo lớp” để đổi danh sách. ComboBox “Lớp” ở hồ sơ dùng khi thêm/sửa.
- Chọn dòng hoặc Tìm theo mã để nạp hồ sơ.
- Thêm mới đưa form về chế độ INSERT. Sau khi chọn/tìm/lưu thành công, nút chuyển sang Cập nhật.
- Cập nhật dùng mã gốc trong WHERE và mã mới trong SET, cho phép sửa mã tối đa 20 ký tự.
- Giới tính dùng CheckBox Nam theo đề. Chọn là Nam, bỏ chọn là Nữ.
- Xóa yêu cầu xác nhận. Các trường nhập bị khóa tạm thời trong lúc truy cập dữ liệu.
- Điểm nhập theo thiết lập định dạng số của Windows.

## Kiểm tra
Từ thư mục solution chạy ./scripts/verify.ps1.
Để kiểm tra SQL, đặt biến môi trường QLHOCSINH_CONNECTION_STRING rồi chạy ./scripts/verify.ps1 -Integration.
Có thể chạy trực tiếp dotnet build và dotnet run --project src/QLHocSinh.Checks -c Release -- --integration.
Kiểm tra tích hợp thêm/xóa fixture có mã ngẫu nhiên của chính lần chạy.
Kết quả ghi verification-results.json. Bản bàn giao giữ kết quả thực tại docs/evidence/verification-results.json.

## Tài liệu và Gen AI
Báo cáo Word trong docs gồm user story, sơ đồ phân tích/thiết kế, kiến trúc, schema, phối hợp sự kiện, wireframe, UAT, ảnh Form và nhật ký ứng dụng AI.
Sơ đồ Mermaid chỉnh sửa trong docs/diagrams.
CI dùng khi đưa thư mục này vào root một Git repository trên GitHub. Pipeline kiểm tra BLL, build/publish. Kiểm tra SQL tích hợp chạy riêng với biến môi trường.

## Giới hạn và hướng mở rộng
DAL/BO có CRUD lớp học để tái sử dụng. Form tập trung tiếp nhận và quản lý học sinh.
Hai phiên cùng sửa một hồ sơ dùng cơ chế lần lưu cuối ghi đè. Khi triển khai nhiều người, bổ sung rowversion.
Danh sách tải toàn bộ lớp đang chọn, thời gian/bộ nhớ O(n). Thêm phân trang khi dữ liệu lớn.
Các phần nâng cao đã có mã chạy trong `src/QLHocSinh.UiChecks`, `tools` và `scripts`. Chi tiết và giới hạn ở phần dưới.

## Chạy bộ kiểm chứng nâng cao

Máy cần Windows, .NET 8 SDK và Python 3.11 trở lên (công cụ Python chỉ dùng thư viện chuẩn).

~~~powershell
./scripts/advanced-pipeline.ps1 -PythonExe python
# Có SQL Server và schema của bài trước:
./scripts/advanced-pipeline.ps1 -PythonExe python -Integration
~~~

Pipeline gồm kiểm tra kiến trúc, build, BLL/SQL tùy chọn, kiểm thử Form tự chữa lành, công cụ AI/chất lượng, publish, triển khai và rollback, kiểm tra an toàn gói.
Kết quả JSON và log ở `artifacts/advanced`. Không gọi `-Integration` thì không yêu cầu SQL Server: chạy 19 ca BLL và kiểm tra cấu hình của gói triển khai.
Có `-Integration` chạy 31 ca BLL/SQL và kiểm tra kết nối DB của gói. Dữ liệu kiểm thử SQL có mã ngẫu nhiên, được dọn sau chạy.

## Kiểm thử tự chữa lành

`QLHocSinh.UiChecks` khởi tạo MainForm thật với DAO bộ nhớ. Bộ phân loại Multinomial Naive Bayes học từ các mô tả UI tổng hợp trong `data/selector-training.json`.
Khi tên ô mã, ô họ tên và nút lưu bị đổi ở phiên Form kiểm thử, bộ tìm kiếm xét loại control, nhãn, điểm mô hình và khoảng cách giữa hai ứng viên.
Nếu đủ điều kiện, runner dùng locator mới để chạy các sự kiện thật của Form, rồi kiểm tra INSERT/UPDATE/FIND và nội dung lưới.
Nếu mơ hồ, thiếu độ tin cậy hoặc là thao tác ngoài allowlist, runner dừng. Đây là kiểm thử tích hợp trong tiến trình WinForms, không phải kiểm thử chuột/bàn phím giữa các tiến trình.
`ui-self-healing.json` ghi locator trước/sau và các ca đã chạy. Không sửa tên control của ứng dụng người dùng, không ghi học sinh QA vào SQL.

## Dự báo rủi ro và quản trị nợ kỹ thuật

~~~powershell
python tools/ai_quality.py all
~~~

Logistic regression huấn luyện trên 270 dòng và đánh giá trên 90 dòng lịch sử CI **tổng hợp**, hạt giống cố định. Các đặc trưng đều thuộc thời điểm trước triển khai; không đưa nhãn lỗi vào đầu vào dự báo.
`risk-evaluation.json` có accuracy, precision, recall, confusion matrix và baseline. Điểm rủi ro chỉ gợi ý mức kiểm tra, không bỏ qua gate bắt buộc và không cho phép triển khai thật.
Chưa có lịch sử CI thực để xác nhận độ chính xác ngoài bộ tổng hợp.

`technical-debt.json` là thống kê từ vựng gần đúng theo tệp, không phải độ phức tạp cyclomatic chính xác. Cảnh báo tệp MainForm dài đã được xử lý bằng tách partial class theo xử lý, bố cục, kiểu hiển thị; interface công khai và logic nghiệp vụ giữ nguyên.
`rca.json` là hồ sơ chẩn đoán Codex hỗ trợ soạn, kèm đối chiếu bằng chứng hồi quy; công cụ không giả lập một dịch vụ LLM đang phân tích log trực tiếp.

## Hạ tầng dưới dạng mã và khôi phục

`infrastructure/local-plan.json` mô tả môi trường triển khai desktop cục bộ. `deploy-local.ps1` tạo release bất biến, kiểm tra SHA-256 và chuyển con trỏ `current.json`; Rollback quay về release trước.
Áp dụng lại cùng release không thay đổi con trỏ. Đường dẫn manifest vượt thư mục, checksum sai và thư mục triển khai ngoài workspace bị từ chối.
Script không tạo lại DB, không chỉnh firewall, không cài dịch vụ hoặc thay cấu hình toàn máy. SQL Server hiện có được tái sử dụng.
`--check-config` kiểm tra cấu hình, `--self-check` kiểm tra thêm đọc danh mục lớp từ DB và trả exit code/JSON. Không xuất danh sách học sinh vào log sức khỏe.

## GitHub Actions và Jenkins

`.github/workflows/ci.yml` chạy cùng pipeline trên Windows, tải lên log/JSON và gói ứng dụng. SQL tích hợp vẫn kiểm chứng cục bộ; runner GitHub không có DB của máy người học.
`Jenkinsfile` gọi cùng script trên agent có nhãn `windows-dotnet`, .NET 8 và Python. File đã được soạn để tái sử dụng; trạng thái Jenkins thực phải được ghi theo môi trường có chạy Jenkins.
Báo cáo Word và ảnh minh chứng được bàn giao cục bộ; không đưa các tệp đó lên repository công khai qua Git.

Repository: https://github.com/BaoThien1805/BTTH04. [Lần chạy GitHub Actions đã xác minh thành công](https://github.com/BaoThien1805/BTTH04/actions/runs/48707531545).
Artifact của run này xác nhận 19 ca BLL, 14 ca Form, 7 ca công cụ AI và 8 stage pipeline đều đạt. 12 ca SQL được kiểm chứng riêng trên laptop, không được suy ra từ runner GitHub.
Chạy `./scripts/publish-github.ps1` sau khi commit các thay đổi đã rà soát. Script kiểm tra origin, push nhánh main và theo dõi workflow của đúng SHA; kết quả máy hiện tại ghi ở `docs/evidence/github-run.json` (tệp sinh tự động, không commit lại để tránh vòng lặp CI).

## Đo hiệu quả dùng Gen AI

`scripts/measure-productivity.ps1` cung cấp đồng hồ ghi nhận hai chế độ Manual/Assisted. Mỗi cặp cần cùng tiêu chí chấp nhận, tác vụ có độ khó tương đương và tính cả kiểm tra/sửa lỗi.
Tỷ lệ tiết kiệm thời gian = `(thời gian Manual - thời gian Assisted) / thời gian Manual * 100%`; chỉ so cặp đều đạt tiêu chí và nêu ảnh hưởng thứ tự/học lại tác vụ.
Chưa có dữ liệu thời gian do người tham gia thực hiện, nên không tuyên bố tăng năng suất con người 20–50%. Thời gian chạy pipeline và accuracy ML đo các đại lượng khác.
