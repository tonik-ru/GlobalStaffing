<%@ Page Title="Home Page" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.vb" Inherits="GlobalStaffing._Default" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <%--<div class="jumbotron homeBnr">
        <h1>Global Staffing</h1>
        <p class="lead">Management made easy.</p>
        <p id="hpLogin" runat="server"><a href="/Login" class="btn btn-primary btn-lg">Login &raquo;</a></p>
    </div>--%>

    <div class="container page_main clearfix">
        <div class="row homeInfoBoxes animated fadeIn">
            <div class="col-md-4 col">
                <div class="homeInfoBox">
                    <h2>Getting Started</h2>
                    <p>
                        Maange Segments
                    </p>
                    <div class="homeInfoBoxBtns">
                        <a class="btn btn-primary" href="/Recipient">Recipients &raquo;</a>
                        <a class="btn btn-primary" href="/Profiles">Profiles &raquo;</a>
                    </div>
                </div>
            </div>
            <div class="col-md-4 col">
                <div class="homeInfoBox">
                    <h2>Projects</h2>
                    <p>
                        Allocate Budgets
                    </p>
                    <div class="homeInfoBoxBtns">
                        <a class="btn btn-primary" href="/Pay/Bill">Allocate &raquo;</a>
                    </div>
                </div>
            </div>
            <div class="col-md-4 col">
                <div class="homeInfoBox">
                    <h2>Manage Team</h2>
                    <p>
                        Assign granual permissions for contractors you work with.
                    </p>
                    <div class="homeInfoBoxBtns">
                        <a class="btn btn-primary" href="/Users">Users &raquo;</a>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
