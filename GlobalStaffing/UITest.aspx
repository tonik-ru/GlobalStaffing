<%@ Page Language="vb" Async="true" AutoEventWireup="false" CodeBehind="UITest.aspx.vb" Inherits="GlobalStaffing.UITest" %>

<head>
    <meta charset="utf-8" />
    <meta name="viewport"content="height=device-height,width=device-width,initial-scale=1.0,maximum-scale=1.0,minimum-scale=1.0,user-scalable=no,minimal-ui"/>

    <link href="/ui/public/build/bba-bundle-top.css" rel="stylesheet" />
    <link href="/ui/public/build/bba-bundle.css" rel="stylesheet" />
    <link href="/ui/public/index.css" rel="stylesheet" />
    <link href="/ui/public/contentTheme/1/webapp-theme.css" rel="stylesheet" />
    <script type='module' src='/ui/public/build/main.js<%=cacheVersion%>'></script>
</head>


<div class="p20">

    <div id="bbaSvelte-UITester"></div>

    <hr style="margin:50px 0;">
    <h3 style="font-size:22px; margin:10px 0 60px;">Components Tester</h3>
    <div id="bbaSvelte-Dashboard"></div>

</div>
<link href="/ui/public/build/bba-bundle-bottom.css" rel="stylesheet" />
<link href="/ui/public/contentTheme/1/webapp_low-theme.css" rel="stylesheet" />