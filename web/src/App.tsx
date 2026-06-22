import { useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { BrowserRouter, Navigate, Route, Routes, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import axios from 'axios'
import {
  AuditOutlined,
  BarChartOutlined,
  EyeOutlined,
  FilePdfOutlined,
  LinkOutlined,
  LoginOutlined,
  LogoutOutlined,
  TeamOutlined,
  UserOutlined,
} from '@ant-design/icons'
import {
  Avatar,
  Button,
  Card,
  Drawer,
  Empty,
  Form,
  Input,
  InputNumber,
  Layout,
  Menu,
  Modal,
  Popconfirm,
  Space,
  Table,
  Tabs,
  Tag,
  Typography,
  Upload,
  message,
} from 'antd'
import './App.css'
import PlatformData from './components/PlatformData'

const { Header, Content, Sider } = Layout
const { Title, Text, Paragraph } = Typography

const api = axios.create({ baseURL: '/api' })
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('access_token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

type Resume = {
  id: number
  displayName: string
  title: string
  status: string
  avatarUrl?: string
  phone?: string
  email?: string
  city?: string
  jobIntention?: string
  workYears?: number
  website?: string
  summary?: string
  educations?: Array<{ school: string; major?: string; degree?: string; description?: string }>
  works?: Array<{ company: string; position?: string; description?: string }>
  projects?: Array<{ id: number; name: string; role?: string; techStack?: string; description?: string; images?: Array<{ file?: { url: string } }> }>
  skills?: Array<{ name: string; level: number }>
}

function useAuth() {
  const [token, setToken] = useState(localStorage.getItem('access_token'))
  return {
    token,
    login: (nextToken: string) => {
      localStorage.setItem('access_token', nextToken)
      setToken(nextToken)
    },
    logout: () => {
      localStorage.removeItem('access_token')
      setToken(null)
    },
  }
}

function LoginPage({ onLogin }: { onLogin: (token: string) => void }) {
  const navigate = useNavigate()
  const [loading, setLoading] = useState(false)

  const submit = async (values: { username: string; password: string }) => {
    setLoading(true)
    try {
      const { data } = await api.post('/auth/login', values)
      onLogin(data.accessToken)
      message.success('登录成功')
      navigate('/admin/platform')
    } catch {
      message.error('账号或密码错误')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="login-page">
      <Card className="login-card">
        <Title level={3}>简历管理系统</Title>
        <Text type="secondary">默认超管：胡国芳 / andy@930!.</Text>
        <Form layout="vertical" onFinish={submit} initialValues={{ username: '胡国芳' }} className="login-form">
          <Form.Item name="username" label="账号" rules={[{ required: true }]}>
            <Input prefix={<UserOutlined />} />
          </Form.Item>
          <Form.Item name="password" label="密码" rules={[{ required: true }]}>
            <Input.Password />
          </Form.Item>
          <Button block type="primary" htmlType="submit" loading={loading} icon={<LoginOutlined />}>
            登录
          </Button>
        </Form>
      </Card>
    </div>
  )
}

function AdminLayout({ onLogout }: { onLogout: () => void }) {
  const navigate = useNavigate()
  const location = useLocation()
  const selected = useMemo(() => {
    if (location.pathname.includes('/users')) return '/admin/users'
    if (location.pathname.includes('/logs')) return '/admin/logs'
    if (location.pathname.includes('/platform')) return '/admin/platform'
    return '/admin/resumes'
  }, [location.pathname])

  return (
    <Layout className="admin-layout">
      <Sider breakpoint="lg" collapsedWidth={0}>
        <div className="brand">Resume Admin</div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={[selected]}
          onClick={({ key }) => navigate(key)}
          items={[
            { key: '/admin/platform', icon: <BarChartOutlined />, label: '平台数据' },
            { key: '/admin/resumes', icon: <FilePdfOutlined />, label: '简历管理' },
            { key: '/admin/users', icon: <TeamOutlined />, label: '用户管理' },
            { key: '/admin/logs', icon: <AuditOutlined />, label: '日志审计' },
          ]}
        />
      </Sider>
      <Layout>
        <Header className="topbar">
          <span>后台管理</span>
          <Button icon={<LogoutOutlined />} onClick={onLogout}>
            退出
          </Button>
        </Header>
        <Content className="content">
          <Routes>
            <Route path="platform" element={<PlatformData />} />
            <Route path="resumes" element={<ResumeManager />} />
            <Route path="users" element={<UsersPage />} />
            <Route path="logs" element={<LogsPage />} />
            <Route path="*" element={<Navigate to="platform" replace />} />
          </Routes>
        </Content>
      </Layout>
    </Layout>
  )
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="section">
      <Title level={4}>{title}</Title>
      <div>{children || <Text type="secondary">暂无</Text>}</div>
    </div>
  )
}

function ResumeView({ resume }: { resume: Resume }) {
  const metaItems = [
    { label: '城市', value: resume.city },
    { label: '工作年限', value: resume.workYears != null ? `${resume.workYears} 年` : undefined },
    { label: '手机', value: resume.phone },
    { label: '邮箱', value: resume.email, fullWidth: true },
    { label: '求职意向', value: resume.jobIntention, fullWidth: true },
  ].filter((item) => item.value)

  return (
    <div className="resume-view">
      <div className="resume-header">
        <Avatar size={96} src={resume.avatarUrl} className="resume-avatar">
          {!resume.avatarUrl ? resume.displayName?.slice(0, 1) : null}
        </Avatar>
        <div className="resume-header-main">
          <Title level={2} className="resume-name">{resume.displayName}</Title>
          {resume.title ? <div className="resume-title">{resume.title}</div> : null}
          {metaItems.length > 0 ? (
            <div className="resume-meta-grid">
              {metaItems.map((item) => (
                <div key={item.label} className={`resume-meta-item${item.fullWidth ? ' full-width' : ''}`}>
                  <span className="resume-meta-label">{item.label}</span>
                  <span className="resume-meta-value">{item.value}</span>
                </div>
              ))}
            </div>
          ) : null}
        </div>
      </div>

      <Section title="自我评价">
        {resume.summary ? <Paragraph className="resume-text">{resume.summary}</Paragraph> : null}
      </Section>
      <Section title="工作经历">
        {resume.works?.length ? resume.works.map((work, index) => (
          <Card key={index} size="small" className="nested-card" title={`${work.company}${work.position ? ` · ${work.position}` : ''}`}>
            <Paragraph className="resume-text">{work.description}</Paragraph>
          </Card>
        )) : null}
      </Section>
      <Section title="项目经验">
        {resume.projects?.length ? resume.projects.map((project) => (
          <Card key={project.id} size="small" className="nested-card" title={project.name}>
            {project.role ? <div className="resume-project-role">角色：{project.role}</div> : null}
            <Paragraph className="resume-text">{project.description}</Paragraph>
            {project.techStack ? <div className="resume-project-tech">{project.techStack}</div> : null}
            {project.images?.length ? (
              <div className="project-images">
                {project.images.map((image, index) => <img key={index} src={image.file?.url} alt={project.name} />)}
              </div>
            ) : null}
          </Card>
        )) : null}
      </Section>
      <Section title="技能">
        {resume.skills?.length ? (
          <div className="resume-skills">
            {resume.skills.map((x) => <Tag key={x.name}>{x.name}</Tag>)}
          </div>
        ) : null}
      </Section>
    </div>
  )
}

function ResumeManager() {
  const [items, setItems] = useState<Resume[]>([])
  const [editing, setEditing] = useState<Resume | null>(null)
  const [open, setOpen] = useState(false)
  const [previewOpen, setPreviewOpen] = useState(false)
  const [previewResume, setPreviewResume] = useState<Resume | null>(null)
  const [shareOpen, setShareOpen] = useState(false)
  const [shareResumeId, setShareResumeId] = useState<number | null>(null)
  const [shareLoading, setShareLoading] = useState(false)
  const [form] = Form.useForm()
  const [shareForm] = Form.useForm()

  const load = async () => {
    const { data } = await api.get('/resumes')
    setItems(data)
  }

  useEffect(() => {
    load()
  }, [])

  const save = async () => {
    const values = await form.validateFields()
    const payload = {
      ...values,
      gender: values.gender ?? 0,
      educations: [],
      works: values.works ?? [],
      projects: values.projectName
        ? [{ name: values.projectName, role: values.projectRole, techStack: values.techStack, description: values.projectDescription, sortOrder: 0 }]
        : [],
      skills: values.skills ? values.skills.split(',').filter(Boolean).map((name: string, index: number) => ({ name: name.trim(), level: 3, sortOrder: index })) : [],
    }
    if (editing) {
      await api.put(`/resumes/${editing.id}`, payload)
    } else {
      await api.post('/resumes', payload)
    }
    message.success('保存成功')
    setOpen(false)
    setEditing(null)
    form.resetFields()
    load()
  }

  const edit = async (row: Resume) => {
    const { data } = await api.get(`/resumes/${row.id}`)
    setEditing(data)
    form.setFieldsValue({
      ...data,
      projectName: data.projects?.[0]?.name,
      projectRole: data.projects?.[0]?.role,
      techStack: data.projects?.[0]?.techStack,
      projectDescription: data.projects?.[0]?.description,
      works: data.works ?? [],
      skills: data.skills?.map((x: { name: string }) => x.name).join(','),
    })
    setOpen(true)
  }

  const publish = async (id: number) => {
    await api.post(`/resumes/${id}/publish`)
    message.success('已发布')
    load()
  }

  const openShare = (id: number) => {
    setShareResumeId(id)
    shareForm.setFieldsValue({ expiresInMinutes: 60 })
    setShareOpen(true)
  }

  const createLink = async () => {
    const { expiresInMinutes } = await shareForm.validateFields()
    if (!shareResumeId) return
    setShareLoading(true)
    try {
      const expiresAt = new Date(Date.now() + expiresInMinutes * 60 * 1000).toISOString()
      const { data } = await api.post(`/resumes/${shareResumeId}/share-links`, { expiresAt, maxViews: null })
      setShareOpen(false)
      Modal.info({
        title: '分享链接已生成',
        content: (
          <div>
            <Text type="secondary">有效期：{expiresInMinutes} 分钟</Text>
            <Input.TextArea className="share-url-input" value={`${location.origin}${data.url}`} autoSize readOnly />
          </div>
        ),
      })
    } catch {
      message.error('生成分享链接失败，请确认简历已发布')
    } finally {
      setShareLoading(false)
    }
  }

  const preview = async (row: Resume) => {
    const { data } = await api.get(`/resumes/${row.id}`)
    setPreviewResume(data)
    setPreviewOpen(true)
  }

  const downloadPdf = async (resume: Resume) => {
    const response = await api.get(`/resumes/${resume.id}/export-pdf`, { responseType: 'blob' })
    const href = URL.createObjectURL(response.data)
    const link = document.createElement('a')
    link.href = href
    link.download = `${resume.displayName}-简历.pdf`
    link.click()
    URL.revokeObjectURL(href)
  }

  return (
    <Card
      title="简历管理"
      extra={(
        <Button
          type="primary"
          onClick={() => {
            setEditing(null)
            form.resetFields()
            setOpen(true)
          }}
        >
          新增简历
        </Button>
      )}
    >
      <Table
        rowKey="id"
        dataSource={items}
        columns={[
          { title: '姓名', dataIndex: 'displayName' },
          { title: '标题', dataIndex: 'title' },
          { title: '状态', dataIndex: 'status', render: (v) => <Tag color={v === 'PUBLISHED' ? 'green' : 'default'}>{v}</Tag> },
          {
            title: '操作',
            render: (_, row) => (
              <Space wrap>
                <Button size="small" onClick={() => edit(row)}>编辑</Button>
                <Button size="small" icon={<EyeOutlined />} onClick={() => preview(row)}>预览</Button>
                <Button size="small" onClick={() => publish(row.id)}>发布</Button>
                <Button size="small" icon={<LinkOutlined />} onClick={() => openShare(row.id)}>分享</Button>
                <Button size="small" icon={<FilePdfOutlined />} onClick={() => downloadPdf(row)}>PDF</Button>
              </Space>
            ),
          },
        ]}
      />

      <Modal
        title="生成分享链接"
        open={shareOpen}
        onCancel={() => setShareOpen(false)}
        onOk={createLink}
        confirmLoading={shareLoading}
        okText="生成链接"
        destroyOnHidden
      >
        <Form form={shareForm} layout="vertical">
          <Form.Item
            name="expiresInMinutes"
            label="Token 有效期（分钟）"
            rules={[{ required: true, message: '请设置有效期' }]}
            extra="链接将在指定分钟数后失效"
          >
            <InputNumber min={1} max={525600} style={{ width: '100%' }} placeholder="例如：60 表示 1 小时" />
          </Form.Item>
        </Form>
      </Modal>

      <Drawer
        className="resume-preview-drawer"
        open={previewOpen}
        title="简历预览"
        width={900}
        onClose={() => setPreviewOpen(false)}
      >
        {previewResume ? <ResumeView resume={previewResume} /> : <Empty description="加载中..." />}
      </Drawer>

      <Drawer
        open={open}
        title={editing ? '编辑简历' : '新增简历'}
        width={860}
        onClose={() => setOpen(false)}
        extra={(
          <Space>
            <Button onClick={() => setOpen(false)}>取消</Button>
            <Button type="primary" onClick={save}>保存</Button>
          </Space>
        )}
      >
        <Form form={form} layout="vertical">
          <Tabs
            items={[
              {
                key: 'base',
                label: '基本信息',
                children: (
                  <>
                    <div className="avatar-editor">
                      <Avatar size={96} src={editing?.avatarUrl} icon={<UserOutlined />} />
                      <div className="avatar-actions">
                        <Upload
                          name="file"
                          showUploadList={false}
                          disabled={!editing}
                          action={editing ? `/api/resumes/${editing.id}/avatar` : undefined}
                          headers={{ Authorization: `Bearer ${localStorage.getItem('access_token')}` }}
                          onChange={({ file }) => {
                            if (file.status === 'done' && editing) {
                              message.success('头像已上传')
                              edit(editing)
                              load()
                            }
                          }}
                        >
                          <Button disabled={!editing}>上传头像</Button>
                        </Upload>
                        <Text type="secondary">
                          {!editing ? '请先保存简历基本信息，再上传头像。' : '支持 jpg/png/webp，建议使用正方形头像。'}
                        </Text>
                      </div>
                    </div>
                    <Form.Item name="displayName" label="姓名" rules={[{ required: true }]}>
                      <Input />
                    </Form.Item>
                    <Form.Item name="title" label="标题" rules={[{ required: true }]}>
                      <Input placeholder="胡国芳-.NET 开发工程师" />
                    </Form.Item>
                    <Space>
                      <Form.Item name="city" label="城市"><Input /></Form.Item>
                      <Form.Item name="workYears" label="工作年限"><InputNumber min={0} /></Form.Item>
                    </Space>
                    <Form.Item name="phone" label="手机号"><Input /></Form.Item>
                    <Form.Item name="email" label="邮箱"><Input /></Form.Item>
                    <Form.Item name="jobIntention" label="求职意向"><Input /></Form.Item>
                    <Form.Item name="summary" label="个人亮点 / 自我评价">
                      <Input.TextArea
                        rows={8}
                        placeholder={'例如：\n1. 丰富的 .NET 开发经验\n- 拥有 4 年 C#、.NET、ASP.NET Core、Web API 开发经验。\n2. 全栈开发能力\n- 熟悉前端技术、RESTful API、CI/CD。'}
                      />
                    </Form.Item>
                  </>
                ),
              },
              {
                key: 'work',
                label: '工作经历',
                children: (
                  <Form.List name="works">
                    {(fields, { add, remove }) => (
                      <>
                        <Button type="dashed" onClick={() => add({ sortOrder: fields.length })} block>
                          添加工作经历
                        </Button>
                        {fields.map((field, index) => (
                          <Card
                            key={field.key}
                            size="small"
                            className="nested-card"
                            title={`工作经历 ${index + 1}`}
                            extra={(
                              <Popconfirm title="确认删除？" onConfirm={() => remove(field.name)}>
                                <Button size="small" danger>删除</Button>
                              </Popconfirm>
                            )}
                          >
                            <Space wrap className="form-row">
                              <Form.Item name={[field.name, 'company']} label="公司" rules={[{ required: true }]}>
                                <Input placeholder="湖南昊宇辉锋智慧科技有限公司" />
                              </Form.Item>
                              <Form.Item name={[field.name, 'position']} label="职位">
                                <Input placeholder=".NET 高级开发" />
                              </Form.Item>
                              <Form.Item name={[field.name, 'sortOrder']} label="排序">
                                <InputNumber min={0} />
                              </Form.Item>
                            </Space>
                            <Form.Item name={[field.name, 'description']} label="岗位职责 / 岗位成绩">
                              <Input.TextArea
                                rows={8}
                                placeholder={'岗位职责：\n1. 参与需求分析、工作量评估、核心框架搭建；\n2. Docker 容器编排、Nginx 部署、CI/CD 集成。\n\n岗位成绩：\n1. 完成项目交付；\n2. 搭建微服务项目。'}
                              />
                            </Form.Item>
                          </Card>
                        ))}
                      </>
                    )}
                  </Form.List>
                ),
              },
              {
                key: 'project',
                label: '项目经验（可选）',
                children: (
                  <>
                    <Form.Item name="projectName" label="项目名称"><Input /></Form.Item>
                    <Form.Item name="projectRole" label="担任角色"><Input /></Form.Item>
                    <Form.Item name="techStack" label="技术栈"><Input /></Form.Item>
                    <Form.Item name="projectDescription" label="项目描述"><Input.TextArea rows={4} /></Form.Item>
                    <Form.Item name="skills" label="技能（逗号分隔）"><Input placeholder="C#, React, EF Core" /></Form.Item>
                    <Text type="secondary">项目介绍图可在保存项目后通过后端接口上传，列表页会在公开简历中展示。</Text>
                  </>
                ),
              },
            ]}
          />
        </Form>
      </Drawer>
    </Card>
  )
}

function UsersPage() {
  const [items, setItems] = useState([])
  useEffect(() => {
    api.get('/users').then(({ data }) => setItems(data))
  }, [])
  return (
    <Card title="用户管理">
      <Table rowKey="id" dataSource={items} columns={[
        { title: '账号', dataIndex: 'username' },
        { title: '姓名', dataIndex: 'realName' },
        { title: '邮箱', dataIndex: 'email' },
        { title: '角色', dataIndex: 'roles', render: (roles: string[]) => roles?.map((x) => <Tag key={x}>{x}</Tag>) },
      ]} />
    </Card>
  )
}

function LogsPage() {
  const [ops, setOps] = useState([])
  const [access, setAccess] = useState([])
  useEffect(() => {
    api.get('/audit/operations').then(({ data }) => setOps(data))
    api.get('/audit/access').then(({ data }) => setAccess(data))
  }, [])
  return (
    <Tabs items={[
      { key: 'ops', label: '操作日志', children: <Table rowKey="id" dataSource={ops} columns={[
        { title: '模块', dataIndex: 'module' },
        { title: '动作', dataIndex: 'action' },
        { title: '操作人', dataIndex: 'username' },
        { title: 'IP', dataIndex: 'ipAddress' },
        { title: '时间', dataIndex: 'createdAt' },
      ]} /> },
      { key: 'access', label: '访问日志', children: <Table rowKey="id" dataSource={access} columns={[
        { title: '简历ID', dataIndex: 'resumeId' },
        { title: 'IP', dataIndex: 'ipAddress' },
        { title: 'UA', dataIndex: 'userAgent' },
        { title: '时间', dataIndex: 'accessTime' },
      ]} /> },
    ]} />
  )
}

function PublicResume() {
  const { id } = useParams()
  const [params] = useSearchParams()
  const [resume, setResume] = useState<Resume | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    api.get(`/public/resumes/${id}?token=${params.get('token') ?? ''}`)
      .then(({ data }) => setResume(data))
      .catch(() => setError('链接无效、已过期或简历未发布'))
  }, [id, params])

  if (error) return <Empty className="public-empty" description={error} />
  if (!resume) return <div className="public-page">加载中...</div>

  return (
    <div className="public-page">
      <ResumeView resume={resume} />
    </div>
  )
}

function Protected({ token, children }: { token: string | null; children: ReactNode }) {
  return token ? children : <Navigate to="/login" replace />
}

function App() {
  const auth = useAuth()
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage onLogin={auth.login} />} />
        <Route path="/r/:id" element={<PublicResume />} />
        <Route path="/admin/*" element={<Protected token={auth.token}><AdminLayout onLogout={auth.logout} /></Protected>} />
        <Route path="*" element={<Navigate to={auth.token ? '/admin/platform' : '/login'} replace />} />
      </Routes>
    </BrowserRouter>
  )
}

export default App
