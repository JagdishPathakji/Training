# ABOUT PROJECT

This project targets .NET Framework 4.8. 

.NET Framework is the platform that runs the application.

It is a web application. That means a user or another program sends it a web request, and the application sends back a web response. In this project, some responses are web pages are some are data in JSON format.

There are two kinds of web work here:
- MVC handles web pages. For example, the Home page.MVC is short for Model-View-Conroller. 
- Web API handles requests for data. For example, getting articles or logging in.

A request might follow this path:
```plaintext
Request for the Home page -> MVC Code -> Web Page
Request for article data -> Web API Code -> JSON Data
```
JSON is a text format that program commonly use to exchange data. 