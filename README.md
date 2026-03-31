# RestaurantFinder - Samsung Tizen TV NUI App

Samsung Tizen Smart TV용 음식점 검색 및 예약 앱. TV 채널에서 감지한 위치/메뉴 키워드를 기반으로 주변 맛집을 검색하고, TV 리모컨으로 간편하게 예약할 수 있습니다.

## 주요 기능

- **맛집 검색**: Naver Local Search API + Google Gemini AI로 음식점 정보 조회
- **AI 리뷰/설명**: Gemini AI가 음식점별 설명, 리뷰 요약, 대표 메뉴 생성
- **사진 표시**: Naver Image Search 또는 Google Places API로 음식 사진 로드
- **TV 리모컨 UX**: 좌우 키로 음식점 선택, 아래 키로 예약 진입
- **예약 시스템**: 날짜/시간/인원을 상하 키로 간편 설정

## 기술 스택

| 구분 | 기술 |
|------|------|
| Platform | Tizen .NET (TV Profile, API 10.0) |
| Language | C# 9.0 |
| UI Framework | Tizen.NUI (DALi renderer) |
| AI | Google Gemini REST API |
| Search | Naver Open API (Local/Image/Blog) |
| Photos | Google Places API (New) / Naver Image |
| JSON | System.Text.Json 8.0 |

## 프로젝트 구조

```
RestaurantFinder/
├── Program.cs                    # Entry point
├── App.cs                        # NUIApplication, 페이지 네비게이션
├── Pages/
│   ├── DiscoveryPage.cs          # 음식점 카드 5개 표시 (메인)
│   └── ReservationPage.cs        # TV 리모컨 예약 (날짜/시간/인원 스피너)
├── Components/
│   ├── RestaurantCard.cs         # 음식점 카드 (사진, 이름, 리뷰, 메뉴)
│   ├── FocusableButton.cs        # TV 포커스 버튼
│   ├── FocusableInput.cs         # TV 포커스 입력
│   ├── GradientBackground.cs     # 그라데이션 배경
│   └── LoadingSpinner.cs         # 로딩 애니메이션
├── Services/
│   ├── ApiConfig.cs              # API 키 관리 (env/file 기반)
│   ├── RestaurantService.cs      # 데이터 오케스트레이터
│   ├── GooglePlacesService.cs    # Google Places API (New)
│   ├── GeminiService.cs          # Google Gemini AI
│   └── NaverSearchService.cs     # Naver Local/Image/Blog 검색
├── Models/
│   └── Restaurant.cs             # 데이터 모델
├── Utils/
│   └── AppColors.cs              # 색상 팔레트
├── shared/res/
│   └── icon.png                  # 앱 아이콘
├── tizen-manifest.xml            # Tizen 매니페스트
└── RestaurantFinder.csproj       # 프로젝트 설정
```

## API 키 설정

### 방법 1: 환경 변수
```bash
export GEMINI_API_KEY="your_gemini_key"
export GOOGLE_PLACES_API_KEY="your_places_key"
export NAVER_CLIENT_ID="your_naver_id"
export NAVER_CLIENT_SECRET="your_naver_secret"
```

### 방법 2: JSON 파일 (에뮬레이터/디바이스)
```bash
# Gemini
echo '{"api_key":"your_key"}' > /tmp/gemini_api_key.json

# Naver - shared/res/naver_api_key.json 또는 /tmp/naver_api_key.json
echo '{"client_id":"your_id","client_secret":"your_secret"}' > /tmp/naver_api_key.json
```

### 방법 3: AppControl 전달
```bash
app_launcher -s com.samsung.tv.RestaurantFinder -e gemini_api_key "your_key"
```

## 빌드 & 배포

```bash
# 빌드
dotnet build RestaurantFinder.sln

# 설치 (출력: bin/Debug/tizen10.0/com.samsung.tv.RestaurantFinder-1.0.0.tpk)
sdb -s emulator-26101 install bin/Debug/tizen10.0/com.samsung.tv.RestaurantFinder-1.0.0.tpk

# 실행
# sdb shell이 TV 에뮬레이터에서 출력 안됨 (secure_protocol)
# 대안: QEMU 콘솔 포트 2224로 접속
python3 -c "
import socket, time
s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
s.connect(('127.0.0.1', 2224))
time.sleep(0.5)
try: s.recv(4096)
except: pass
s.sendall(b'app_launcher -s com.samsung.tv.RestaurantFinder\n')
time.sleep(3)
print(s.recv(4096).decode())
s.close()
"
```

## 데이터 흐름

```
1. Google Places API Text Search (사진, 리뷰, 영업시간, 전화번호)
   ↓ 실패 시
2. Naver Local Search (음식점 기본 정보)
   + Gemini AI (설명, 리뷰, 메뉴 생성)  ← 병렬
   + Naver Blog Search (블로그 리뷰)     ← 병렬
   + Naver Image Search (음식 사진)      ← 병렬
   ↓ 모두 실패 시
3. Fallback 데이터
```

## Tizen 개발 시 주의사항

1. **csproj**: 반드시 `Tizen.NET.Sdk/1.1.9` SDK 사용, `tizen10.0` 타겟
2. **OnCreate()**: 첫 페이지를 `OnCreate()`에서 바로 로드해야 함
3. **icon.png**: `shared/res/icon.png` 필수
4. **sdb shell**: TV 에뮬레이터에서 출력 안됨 → QEMU 콘솔 포트 2224 사용
5. **HttpClient 타임아웃**: 반드시 설정 (기본값 무한대)
6. **TPK 크기**: 정상 TPK는 300KB+, 50KB면 SDK 설정 오류

## 서명 인증서

```xml
<!-- RestaurantFinder.csproj.user -->
<AuthorPath>C:\Users\{user}\SamsungCertificate\tv-samsung\author.p12</AuthorPath>
<DistributorPath>C:\Users\{user}\SamsungCertificate\tv-samsung\distributor.p12</DistributorPath>
```
