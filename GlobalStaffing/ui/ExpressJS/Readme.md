# ExpressJS Development Guide
> We show short development guide how to use and add new API endpoints to this project in this documentation.

## Structure and functions

- app.mjs
 - This file is a start(index) file of this project. You can integrate or add new third part middlewares to this file.
- .env.development, .env.production
 - You can define or add new `Environment variables` for `development` and `production` here.
- config
 - In this file, we import `Environment variables` respectively and share in whole project globally.
- controllers
 - You can define new controllers for each project section like `Google Places` and `Zammad` parts.
- helpers
 - You can add share needed helpers for project as much as you can.
- middleware
 - There are user defined custom middlewares in this folder like `auth` middleware checking if user is logged in or not.
- routes
 - You can define new routes for each project section like `Google Places` and `Zammad` parts. It's as same as `controllers`.