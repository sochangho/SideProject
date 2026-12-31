#pragma once

#include <Unknwn.h>
#include <OleAuto.h>

static const CLSID CLSID_StaticDataGeneratorCom =
{ 0x95d0574a, 0xee52, 0x4a34, { 0x9f, 0xb8, 0xb2, 0x57, 0x3b, 0x9c, 0xf2, 0xa1 } };

MIDL_INTERFACE("5A4B15AD-97DF-4B2D-BEC9-5C40504CF72B")
IStaticDataGeneratorCom : public IUnknown
{
public:
	virtual HRESULT STDMETHODCALLTYPE LoadDataCount(
		BSTR excelDirectory,
		LONG* tableCount) = 0;

	virtual HRESULT STDMETHODCALLTYPE GetLoadedTableName(
		LONG index,
		BSTR* tableName) = 0;

	virtual HRESULT STDMETHODCALLTYPE GenerateDatabaseTable(
		BSTR tableName,
		BSTR connectionString,
		BSTR* result) = 0;

	virtual HRESULT STDMETHODCALLTYPE GenerateJsonTable(
		BSTR tableName,
		BSTR outputDirectory,
		BSTR* result) = 0;
};
