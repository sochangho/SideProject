#pragma once

#include "StaticDataGeneratorCom.h"
#include <afxstr.h>
#include <vector>

// Small native MFC wrapper around the DataGenerator COM server.
// Create and use this object on the same thread.
class CStaticDataGeneratorClient
{
public:
	CStaticDataGeneratorClient() = default;
	CStaticDataGeneratorClient(const CStaticDataGeneratorClient&) = delete;
	CStaticDataGeneratorClient& operator=(const CStaticDataGeneratorClient&) = delete;

	~CStaticDataGeneratorClient()
	{
		Disconnect();
	}

	HRESULT Connect()
	{
		if (m_generator != nullptr)
			return S_OK;

		HRESULT initResult = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
		if (initResult == S_OK || initResult == S_FALSE)
		{
			m_ownsComInitialization = true;
		}
		else if (initResult != RPC_E_CHANGED_MODE)
		{
			return initResult;
		}

		HRESULT hr = CoCreateInstance(
			CLSID_StaticDataGeneratorCom,
			nullptr,
			CLSCTX_INPROC_SERVER,
			__uuidof(IStaticDataGeneratorCom),
			reinterpret_cast<void**>(&m_generator));

		if (FAILED(hr) && m_ownsComInitialization)
		{
			CoUninitialize();
			m_ownsComInitialization = false;
		}

		return hr;
	}

	void Disconnect()
	{
		if (m_generator != nullptr)
		{
			m_generator->Release();
			m_generator = nullptr;
		}

		if (m_ownsComInitialization)
		{
			CoUninitialize();
			m_ownsComInitialization = false;
		}
	}

	HRESULT LoadTables(const CString& excelDirectory, std::vector<CString>& tableNames)
	{
		tableNames.clear();
		if (m_generator == nullptr)
			return CO_E_NOTINITIALIZED;

		BSTR directory = excelDirectory.AllocSysString();
		LONG tableCount = 0;
		HRESULT hr = m_generator->LoadDataCount(directory, &tableCount);
		SysFreeString(directory);
		if (FAILED(hr))
			return hr;

		tableNames.reserve(static_cast<size_t>(tableCount));
		for (LONG index = 0; index < tableCount; ++index)
		{
			BSTR tableName = nullptr;
			hr = m_generator->GetLoadedTableName(index, &tableName);
			if (FAILED(hr))
			{
				if (tableName != nullptr)
					SysFreeString(tableName);
				tableNames.clear();
				return hr;
			}

			tableNames.emplace_back(tableName != nullptr ? tableName : L"");
			if (tableName != nullptr)
				SysFreeString(tableName);
		}

		return S_OK;
	}

	HRESULT GenerateDatabaseTable(
		const CString& tableName,
		const CString& connectionString,
		CString& result)
	{
		if (m_generator == nullptr)
			return CO_E_NOTINITIALIZED;

		BSTR table = tableName.AllocSysString();
		BSTR connection = connectionString.AllocSysString();
		BSTR returnedText = nullptr;
		HRESULT hr = m_generator->GenerateDatabaseTable(table, connection, &returnedText);
		SysFreeString(table);
		SysFreeString(connection);
		CopyResultText(returnedText, result);
		return hr;
	}

	HRESULT GenerateJsonTable(
		const CString& tableName,
		const CString& outputDirectory,
		CString& result)
	{
		if (m_generator == nullptr)
			return CO_E_NOTINITIALIZED;

		BSTR table = tableName.AllocSysString();
		BSTR directory = outputDirectory.AllocSysString();
		BSTR returnedText = nullptr;
		HRESULT hr = m_generator->GenerateJsonTable(table, directory, &returnedText);
		SysFreeString(table);
		SysFreeString(directory);
		CopyResultText(returnedText, result);
		return hr;
	}

private:
	static void CopyResultText(BSTR returnedText, CString& result)
	{
		result = returnedText != nullptr ? CString(returnedText) : CString();
		if (returnedText != nullptr)
			SysFreeString(returnedText);
	}

	IStaticDataGeneratorCom* m_generator = nullptr;
	bool m_ownsComInitialization = false;
};
