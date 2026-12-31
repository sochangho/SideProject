
// DataGeneratorGUIDlg.h: 헤더 파일
//

#pragma once


// CDataGeneratorGUIDlg 대화 상자
class CDataGeneratorGUIDlg : public CDialogEx
{
// 생성입니다.
public:
	CDataGeneratorGUIDlg(CWnd* pParent = nullptr);	// 표준 생성자입니다.

// 대화 상자 데이터입니다.
#ifdef AFX_DESIGN_TIME
	enum { IDD = IDD_DATAGENERATORGUI_DIALOG };
#endif

	protected:
	virtual void DoDataExchange(CDataExchange* pDX);	// DDX/DDV 지원입니다.


// 구현입니다.
protected:
	HICON m_hIcon;
	CBrush m_consoleBackgroundBrush;

	// 생성된 메시지 맵 함수
	virtual BOOL OnInitDialog();
	afx_msg void OnSysCommand(UINT nID, LPARAM lParam);
	afx_msg void OnPaint();
	afx_msg HCURSOR OnQueryDragIcon();
	afx_msg HBRUSH OnCtlColor(CDC* pDC, CWnd* pWnd, UINT nCtlColor);
	DECLARE_MESSAGE_MAP()

public:
	afx_msg void OnBnClickedButtonRun();
	afx_msg void OnBnClickedButtonBrowseJson();

	afx_msg void OnBnClickedCheck1();
};
