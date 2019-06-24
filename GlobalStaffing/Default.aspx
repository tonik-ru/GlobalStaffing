<%@ Page Title="Home Page" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.vb" Inherits="GlobalStaffing._Default" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="jumbotron homeBnr">
        <h1>Global Staffing</h1>
        <p class="lead">Crypto Currency Management made easy.</p>
        <p><a href="/Login" class="btn btn-primary btn-lg">Login &raquo;</a></p>
    </div>

    <div class="row homeInfoBoxes">
        <div class="col-md-4 col">
            <div class="homeInfoBox">
                <h2>Getting Started</h2>
                <p>
                    Set up unlimitted amount vendors and their profiles in order to pay them later at any time.
                </p>
                <div class="homeInfoBoxBtns">
                    <a class="btn btn-primary" href="/Recipient">Recipients &raquo;</a>
                    <a class="btn btn-primary" href="/Profiles">Profiles &raquo;</a>
                </div>
            </div>
        </div>
        <div class="col-md-4 col">
            <div class="homeInfoBox">
                <h2>Transfer Payments</h2>
                <p>
                    Make single or recurring payments to your vendors in seconds.  All information will be automatically reflected in your Quickbooks right away.
                </p>
                <div class="homeInfoBoxBtns">
                    <a class="btn btn-primary" href="/Transfer">Pay &raquo;</a>
                </div>
            </div>
        </div>
        <div class="col-md-4 col">
            <div class="homeInfoBox">
                <h2>Manage Team</h2>
                <p>
                    Assign granual permissions to your employees in order to track and manage scheduled payments.
                </p>
                <div class="homeInfoBoxBtns">
                    <a class="btn btn-primary" href="/Users">Users &raquo;</a>
                </div>
            </div>
        </div>
    </div>

</asp:Content>
