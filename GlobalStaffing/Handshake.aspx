<%@ Page Language="vb" Async="true" AutoEventWireup="false" CodeBehind="Handshake.aspx.vb" Inherits="GlobalStaffing.Handshake" %>

<head>
    <meta charset="utf-8" />
    <meta name="viewport"content="height=device-height,width=device-width,initial-scale=1.0,maximum-scale=1.0,minimum-scale=1.0,user-scalable=no,minimal-ui"/>

</head>

<script>

    sessionID = sessionID = '<% = Session.SessionID %>';
    //function inIframe() {
    //    try {
    //        return window.self !== window.top;
    //    } catch (e) {
    //        return true;
    //    }
    //}

    //if (inIframe()) {   
    //    console.log('iframe')
    //    // change the * to be the ionic app domain (something like ionic://{bundle id})
    //    window.parent.postMessage(sessionID, '*');
    //}
</script>
