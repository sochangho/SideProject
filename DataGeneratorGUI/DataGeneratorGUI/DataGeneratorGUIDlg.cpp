
// DataGeneratorGUIDlg.cpp: 구현 파일
//

#include "pch.h"
#include "framework.h"
#include "DataGeneratorGUI.h"
#include "DataGeneratorGUIDlg.h"
#include "StaticDataGeneratorClient.h"
#include "afxdialogex.h"
#include <afxdlgs.h>
#include <vector>

#ifdef _DEBUG
#define new DEBUG_NEW
#endif

namespace
{
	CString GetPathRelativeToExecutable(const CString& relativePath)
	{
		TCHAR executablePath[MAX_PATH] = {};
		DWORD length = GetModuleFileName(nullptr, executablePath, MAX_PATH);
		if (length == 0 || length >= MAX_PATH)
			return CString();

		CString fullPath(executablePath);
		int separator = fullPath.ReverseFind(_T('\\'));
		if (separator < 0)
			return CString();

		fullPath = fullPath.Left(separator + 1) + relativePath;
		TCHAR resolvedPath[MAX_PATH] = {};
		DWORD resolvedLength = GetFullPathName(fullPath, MAX_PATH, resolvedPath, nullptr);
		return resolvedLength > 0 && resolvedLength < MAX_PATH
			? CString(resolvedPath)
			: CString();
	}

	void AppendConsoleLine(CWnd* dialog, const CString& line)
	{
		CEdit* console = static_cast<CEdit*>(dialog->GetDlgItem(IDC_EDIT_CONSOLE));
		if (console == nullptr)
			return;

		int textLength = console->GetWindowTextLength();
		console->SetSel(textLength, textLength);
		CString lineWithNewline = line + _T("\r\n");
		console->ReplaceSel(lineWithNewline);
	}
}


// 응용 프로그램 정보에 사용되는 CAboutDlg 대화 상자입니다.

class CAboutDlg : public CDialogEx
{
public:
	CAboutDlg();

// 대화 상자 데이터입니다.
#ifdef AFX_DESIGN_TIME
	enum { IDD = IDD_ABOUTBOX };
#endif

	protected:
	virtual void DoDataExchange(CDataExchange* pDX);    // DDX/DDV 지원입니다.

// 구현입니다.
protected:
	DECLARE_MESSAGE_MAP()
};

CAboutDlg::CAboutDlg() : CDialogEx(IDD_ABOUTBOX)
{
}

void CAboutDlg::DoDataExchange(CDataExchange* pDX)
{
	CDialogEx::DoDataExchange(pDX);
}

BEGIN_MESSAGE_MAP(CAboutDlg, CDialogEx)
END_MESSAGE_MAP()


// CDataGeneratorGUIDlg 대화 상자



CDataGeneratorGUIDlg::CDataGeneratorGUIDlg(CWnd* pParent /*=nullptr*/)
	: CDialogEx(IDD_DATAGENERATORGUI_DIALOG, pParent)
{
	m_hIcon = AfxGetApp()->LoadIcon(IDR_MAINFRAME);
}

void CDataGeneratorGUIDlg::DoDataExchange(CDataExchange* pDX)
{
	CDialogEx::DoDataExchange(pDX);

}

BEGIN_MESSAGE_MAP(CDataGeneratorGUIDlg, CDialogEx)
	ON_WM_SYSCOMMAND()
	ON_WM_PAINT()
	ON_WM_QUERYDRAGICON()
	ON_WM_CTLCOLOR()
	ON_BN_CLICKED(IDC_BUTTON_RUN, &CDataGeneratorGUIDlg::OnBnClickedButtonRun)
	ON_BN_CLICKED(IDC_BUTTON_BROWSE_JSON, &CDataGeneratorGUIDlg::OnBnClickedButtonBrowseJson)
END_MESSAGE_MAP()


// CDataGeneratorGUIDlg 메시지 처리기

BOOL CDataGeneratorGUIDlg::OnInitDialog()
{
	CDialogEx::OnInitDialog();

	// 시스템 메뉴에 "정보..." 메뉴 항목을 추가합니다.

	// IDM_ABOUTBOX는 시스템 명령 범위에 있어야 합니다.
	ASSERT((IDM_ABOUTBOX & 0xFFF0) == IDM_ABOUTBOX);
	ASSERT(IDM_ABOUTBOX < 0xF000);

	CMenu* pSysMenu = GetSystemMenu(FALSE);
	if (pSysMenu != nullptr)
	{
		BOOL bNameValid;
		CString strAboutMenu;
		bNameValid = strAboutMenu.LoadString(IDS_ABOUTBOX);
		ASSERT(bNameValid);
		if (!strAboutMenu.IsEmpty())
		{
			pSysMenu->AppendMenu(MF_SEPARATOR);
			pSysMenu->AppendMenu(MF_STRING, IDM_ABOUTBOX, strAboutMenu);
		}
	}

	// 이 대화 상자의 아이콘을 설정합니다.  응용 프로그램의 주 창이 대화 상자가 아닐 경우에는
	//  프레임워크가 이 작업을 자동으로 수행합니다.
	SetIcon(m_hIcon, TRUE);			// 큰 아이콘을 설정합니다.
	SetIcon(m_hIcon, FALSE);		// 작은 아이콘을 설정합니다.
	m_consoleBackgroundBrush.CreateSolidBrush(RGB(0, 0, 0));

	TCHAR connectionStringBuffer[2048] = {};
	DWORD connectionStringLength = GetEnvironmentVariable(
		_T("GAME_STATIC_TABLES_CONNECTION_STRING"),
		connectionStringBuffer,
		static_cast<DWORD>(_countof(connectionStringBuffer)));
	if (connectionStringLength > 0 && connectionStringLength < _countof(connectionStringBuffer))
	{
		SetDlgItemText(IDC_EDIT_DBCONFIG, connectionStringBuffer);
	}
	else
	{
		SetDlgItemText(
			IDC_EDIT_DBCONFIG,
			_T("Server=localhost;Port=3306;User ID=root;Password=qweasd741@;Database=gamestatictables;Pooling=true;Min Pool Size=0;Max Pool Size=100;AllowUserVariables=True;"));
	}

	// TODO: 여기에 추가 초기화 작업을 추가합니다.

	TCHAR executablePath[MAX_PATH] = {};
	DWORD executablePathLength = GetModuleFileName(nullptr, executablePath, MAX_PATH);
	if (executablePathLength > 0 && executablePathLength < MAX_PATH)
	{
		CString executableDirectory(executablePath);
		int separatorIndex = executableDirectory.ReverseFind(_T('\\'));
		if (separatorIndex >= 0)
		{
			executableDirectory = executableDirectory.Left(separatorIndex);
			CString candidatePath = executableDirectory +
				_T("\\..\\..\\GameClient\\Assets\\TableData");

			TCHAR resolvedPath[MAX_PATH] = {};
			DWORD resolvedPathLength = GetFullPathName(
				candidatePath, MAX_PATH, resolvedPath, nullptr);
			if (resolvedPathLength > 0 && resolvedPathLength < MAX_PATH)
				SetDlgItemText(IDC_EDIT_JSONPATH, resolvedPath);
		}
	}

	return TRUE;  // 포커스를 컨트롤에 설정하지 않으면 TRUE를 반환합니다.
}

void CDataGeneratorGUIDlg::OnSysCommand(UINT nID, LPARAM lParam)
{
	if ((nID & 0xFFF0) == IDM_ABOUTBOX)
	{
		CAboutDlg dlgAbout;
		dlgAbout.DoModal();
	}
	else
	{
		CDialogEx::OnSysCommand(nID, lParam);
	}
}

// 대화 상자에 최소화 단추를 추가할 경우 아이콘을 그리려면
//  아래 코드가 필요합니다.  문서/뷰 모델을 사용하는 MFC 애플리케이션의 경우에는
//  프레임워크에서 이 작업을 자동으로 수행합니다.

void CDataGeneratorGUIDlg::OnPaint()
{
	if (IsIconic())
	{
		CPaintDC dc(this); // 그리기를 위한 디바이스 컨텍스트입니다.

		SendMessage(WM_ICONERASEBKGND, reinterpret_cast<WPARAM>(dc.GetSafeHdc()), 0);

		// 클라이언트 사각형에서 아이콘을 가운데에 맞춥니다.
		int cxIcon = GetSystemMetrics(SM_CXICON);
		int cyIcon = GetSystemMetrics(SM_CYICON);
		CRect rect;
		GetClientRect(&rect);
		int x = (rect.Width() - cxIcon + 1) / 2;
		int y = (rect.Height() - cyIcon + 1) / 2;

		// 아이콘을 그립니다.
		dc.DrawIcon(x, y, m_hIcon);
	}
	else
	{
		CDialogEx::OnPaint();
	}
}

// 사용자가 최소화된 창을 끄는 동안에 커서가 표시되도록 시스템에서
//  이 함수를 호출합니다.
HCURSOR CDataGeneratorGUIDlg::OnQueryDragIcon()
{
	return static_cast<HCURSOR>(m_hIcon);
}



void CDataGeneratorGUIDlg::OnBnClickedButtonRun()
{
	CEdit* console = static_cast<CEdit*>(GetDlgItem(IDC_EDIT_CONSOLE));
	if (console != nullptr)
		console->SetWindowText(_T(""));

	const bool generateDatabase = IsDlgButtonChecked(IDC_CHECK_DB) == BST_CHECKED;
	const bool generateJson = IsDlgButtonChecked(IDC_CHECK_TABLETEXT) == BST_CHECKED;
	if (!generateDatabase && !generateJson)
	{
		AppendConsoleLine(this, _T("[안내] DB 또는 TableText를 선택하세요."));
		return;
	}

	CString connectionString;
	CString jsonOutputDirectory;
	GetDlgItemText(IDC_EDIT_DBCONFIG, connectionString);
	GetDlgItemText(IDC_EDIT_JSONPATH, jsonOutputDirectory);
	connectionString.Trim();
	jsonOutputDirectory.Trim();

	if (generateDatabase && connectionString.IsEmpty())
	{
		AppendConsoleLine(this, _T("[실패] DB Connection을 입력하세요."));
		return;
	}
	if (generateJson && jsonOutputDirectory.IsEmpty())
	{
		AppendConsoleLine(this, _T("[실패] JSON Path를 입력하세요."));
		return;
	}

	CString excelDirectory = GetPathRelativeToExecutable(_T("..\\..\\Excel"));
	if (excelDirectory.IsEmpty())
	{
		AppendConsoleLine(this, _T("[실패] 실행 파일 기준 Excel 경로를 확인할 수 없습니다."));
		return;
	}
	AppendConsoleLine(this, _T("Excel 로드 경로: ") + excelDirectory);

	CStaticDataGeneratorClient generator;
	HRESULT hr = generator.Connect();
	if (FAILED(hr))
	{
		CString message;
		message.Format(_T("[실패] Generator 연결 실패 (HRESULT: 0x%08X)"), static_cast<unsigned int>(hr));
		AppendConsoleLine(this, message);
		return;
	}

	std::vector<CString> tableNames;
	hr = generator.LoadTables(excelDirectory, tableNames);
	if (FAILED(hr))
	{
		CString message;
		message.Format(_T("[실패] Excel 로드 실패 (HRESULT: 0x%08X)"), static_cast<unsigned int>(hr));
		AppendConsoleLine(this, message);
		return;
	}
	if (tableNames.empty())
	{
		AppendConsoleLine(this, _T("[안내] 로드된 테이블이 없습니다."));
		return;
	}

	CString summary;
	summary.Format(_T("로드 완료: %u개 테이블"), static_cast<unsigned int>(tableNames.size()));
	AppendConsoleLine(this, summary);

	if (generateDatabase)
	{
		for (const CString& tableName : tableNames)
		{

			CString result;
			hr = generator.GenerateDatabaseTable(tableName, connectionString, result);
			if (FAILED(hr))
				result.Format(_T("[실패] %s DB 작업 호출 실패 (HRESULT: 0x%08X)"), tableName.GetString(), static_cast<unsigned int>(hr));
			AppendConsoleLine(this, result.IsEmpty() ? tableName + _T(" DB 결과 없음") : result);

		}
	}

	if (generateJson)
	{
		for (const CString& tableName : tableNames)
		{
			CString result;
			hr = generator.GenerateJsonTable(tableName, jsonOutputDirectory, result);
			if (FAILED(hr))
				result.Format(_T("[실패] %s JSON 작업 호출 실패 (HRESULT: 0x%08X)"), tableName.GetString(), static_cast<unsigned int>(hr));
			AppendConsoleLine(this, result.IsEmpty() ? tableName + _T(" JSON 결과 없음") : result);
		}
	}

	AppendConsoleLine(this, _T("작업 완료"));
}

HBRUSH CDataGeneratorGUIDlg::OnCtlColor(CDC* pDC, CWnd* pWnd, UINT nCtlColor)
{
	HBRUSH brush = CDialogEx::OnCtlColor(pDC, pWnd, nCtlColor);
	const bool isConsoleControl =
		(nCtlColor == CTLCOLOR_EDIT || nCtlColor == CTLCOLOR_STATIC) &&
		pWnd != nullptr &&
		pWnd->GetDlgCtrlID() == IDC_EDIT_CONSOLE;
	if (isConsoleControl)
	{
		pDC->SetTextColor(RGB(255, 255, 255));
		pDC->SetBkColor(RGB(0, 0, 0));
		return static_cast<HBRUSH>(m_consoleBackgroundBrush.GetSafeHandle());
	}
	return brush;
}

void CDataGeneratorGUIDlg::OnBnClickedButtonBrowseJson()
{
	CString currentPath;
	GetDlgItemText(IDC_EDIT_JSONPATH, currentPath);

	CFolderPickerDialog folderPicker(
		currentPath.IsEmpty() ? nullptr : currentPath.GetString(),
		OFN_PATHMUSTEXIST,
		this);

	if (folderPicker.DoModal() == IDOK)
		SetDlgItemText(IDC_EDIT_JSONPATH, folderPicker.GetPathName());
}


void CDataGeneratorGUIDlg::OnBnClickedCheck1()
{
	// TODO: 여기에 컨트롤 알림 처리기 코드를 추가합니다.
}
