# Code and Uncompiled XAML

F#不像C#，C#编译器自动添加了许多代码，在F#中最好使用“Code and Uncompiled XAML”模式。

### 内容结构
- 可包含单个元素（如示例中的`DockPanel`），也可包含完整的XAML窗口。
- 元素需遵循WPF命名空间规范，如示例中使用`xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"`。
- 可定义控件并指定名称（如`Button x:Name="button1"`），以便在代码中通过名称查找并操作。
  注意，应该优先使用`x:Name`而不是`Name`。前者`x:Name`是 XAML 语言的内置属性。`Name`是 FrameworkElement 类的属性。

### 编译与部署
- **不参与编译**：该模式下的XAML文件不会被编译为BAML（二进制XAML），而是以原始文本形式存在。
- **部署方式**：需与应用程序可执行文件一同分发，通常放置在同一目录下。
- **项目配置**：在Visual Studio项目中，需将其“生成操作”设为“无”（None），“复制到输出目录”设为“始终复制”（Copy Always），确保文件能正确部署到输出目录。

### 加载与使用
- 可通过`XamlReader.Load()`方法动态解析，将其转换为`DependencyObject`（所有WPF控件的基类）或`Window`类型（若XAML定义的是完整窗口）。
- 解析后的对象可作为窗口内容（如示例中`this.Content = rootElement`），或放入容器控件中。
- 需通过`LogicalTreeHelper.FindLogicalNode()`或`FrameworkElement.FindName()`方法查找XAML中定义的控件，进而在代码中绑定事件、修改属性等。

### XAML文件不可以引用代码文件

在代码加载Xaml的情景中，是代码依赖xaml，XAML文件不可以引用代码，具体表现在以下几个方面：
- **无法指定x:Class属性**：`XamlReader.Load()`方法不支持在XAML中指定`x:Class`属性。通常`x:Class`用于将XAML与后台代码文件关联，若在加载的XAML中使用该属性，会导致加载错误，因为加载逻辑无法将其与代码隐藏类集成。
- **事件处理程序失效**：XAML中定义的事件处理程序属性（如`Button.Click`）无效。使用`XamlReader.Load()`加载XAML后，不会自动关联相应的事件处理代码。若XAML文件中包含类似`<Button Click="Button_Click">Click Me</Button>`这样的代码，加载后点击按钮不会触发`Button_Click`方法，需在代码中通过`LogicalTreeHelper`或`FindName`方法找到控件，再手动绑定事件处理程序。

- 不要在根元素如window元素引用程序集名字空间。比如下面代码会出错。
  ```xaml
    xmlns:local="clr-namespace:Translator8"
    xmlns:sys="clr-namespace:System;assembly=netstandard"
  ```
- **x:Code标签不被支持**：部分XAML环境中（如Silverlight）不支持`x:Code`标签。该标签可在XAML中直接编写代码，但若使用`XamlReader.Load()`加载包含`x:Code`标签的XAML文件，会出现解析错误，无法正常加载。  

xaml文件项目配置：

xaml文件的属性：生成操作，嵌入的资源。复制到输出目录，不复制

